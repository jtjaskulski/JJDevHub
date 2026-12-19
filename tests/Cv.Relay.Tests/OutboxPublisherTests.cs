using Cv.Application.Ports;
using Cv.Contracts;
using Cv.Relay;

using Microsoft.Extensions.Logging.Abstractions;

using Shouldly;

namespace Cv.Relay.Tests
{
    public sealed class OutboxPublisherTests
    {
        [Fact]
        public async Task Publish_once_sends_cv_sections_with_the_section_key()
        {
            string key = Guid.CreateVersion7().ToString("D");
            var delivery = new OutboxDelivery(
                1,
                Guid.CreateVersion7(),
                KafkaTopics.Sections,
                key,
                "cv.position-created.v1",
                1,
                """{"textPl":"Firma"}""",
                "corr",
                1);
            var producer = new RecordingProducer();
            var publisher = new OutboxPublisher(
                new ScriptedReader(delivery),
                producer,
                TimeProvider.System,
                NullLogger<OutboxPublisher>.Instance,
                TimeSpan.FromMilliseconds(1));

            int sent = await publisher.PublishOnceAsync(CancellationToken.None);

            sent.ShouldBe(1);
            producer.Sent.Single().Topic.ShouldBe("cv.sections");
            producer.Sent.Single().Key.ShouldBe(key);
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
    }
}