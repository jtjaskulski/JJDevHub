using Microsoft.Extensions.Logging;

using News.Application.Ports;
using News.Contracts;
using News.Relay;

using Shouldly;

namespace News.Relay.Tests
{
    public sealed class OutboxPublisherTests
    {
        [Fact]
        public async Task Publish_once_sends_news_articles_with_the_slug_key()
        {
            var delivery = new OutboxDelivery(
                1,
                Guid.CreateVersion7(),
                KafkaTopics.Articles,
                "notatka",
                "news.article-created.v1",
                1,
                "{\"slug\":\"notatka\"}",
                "corr",
                1);
            var producer = new RecordingProducer();
            var publisher = new OutboxPublisher(
                new ScriptedReader(delivery),
                producer,
                TimeProvider.System,
                new SilentLog(),
                TimeSpan.FromMilliseconds(1));

            int sent = await publisher.PublishOnceAsync(CancellationToken.None);

            sent.ShouldBe(1);
            producer.Sent.Single().Topic.ShouldBe("news.articles");
            producer.Sent.Single().Key.ShouldBe("notatka");
        }

        private sealed class RecordingProducer : IOutboxProducer
        {
            public List<OutboxDelivery> Sent { get; } = [];

            public Task ProduceAsync(OutboxDelivery delivery, CancellationToken cancellationToken)
            {
                Sent.Add(delivery);
                return Task.CompletedTask;
            }
        }

        private sealed class ScriptedReader(OutboxDelivery delivery) : IOutboxReader
        {
            public Task<IOutboxBatch> LockUnpublishedAsync(CancellationToken cancellationToken)
            {
                return Task.FromResult<IOutboxBatch>(new Batch(delivery));
            }

            private sealed class Batch(OutboxDelivery delivery) : IOutboxBatch
            {
                public IReadOnlyList<OutboxDelivery> Rows { get; } = [delivery];

                public Task MarkPublishedAsync(DateTimeOffset publishedAt, CancellationToken cancellationToken)
                {
                    return Task.CompletedTask;
                }

                public Task RecordFailureAsync(string error, CancellationToken cancellationToken)
                {
                    return Task.CompletedTask;
                }

                public ValueTask DisposeAsync()
                {
                    return ValueTask.CompletedTask;
                }
            }
        }

        private sealed class SilentLog : ILogger<OutboxPublisher>
        {
            public IDisposable BeginScope<TState>(TState state)
                where TState : notnull
            {
                return new Scope();
            }

            public bool IsEnabled(LogLevel logLevel)
            {
                return false;
            }

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
            }

            private sealed class Scope : IDisposable
            {
                public void Dispose()
                {
                }
            }
        }
    }
}