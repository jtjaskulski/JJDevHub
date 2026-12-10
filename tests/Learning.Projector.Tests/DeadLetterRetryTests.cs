using System.Reflection;

using Confluent.Kafka;

using Learning.Infrastructure.Messaging;
using Learning.Infrastructure.Read;
using Learning.Projector;

using Microsoft.Extensions.Logging.Abstractions;

using Shouldly;

namespace Learning.Projector.Tests
{
    public sealed class DeadLetterRetryTests
    {
        [Fact]
        public async Task Dead_letter_publish_stops_after_max_attempts_without_commit()
        {
            var deadLetter = new ThrowingDeadLetter();
            IConsumer<string, string> kafka = DispatchProxy.Create<IConsumer<string, string>, CountingConsumer>();
            var counting = (CountingConsumer)(object)kafka;
            var consumer = new CatalogConsumer(
                new IdleProjection(),
                deadLetter,
                kafka,
                NullLogger<CatalogConsumer>.Instance,
                TimeProvider.System,
                3);
            var result = new ConsumeResult<string, string>
            {
                Message = new Message<string, string> { Key = "lane", Value = "{}" },
            };

            InvalidOperationException exception = await Should.ThrowAsync<InvalidOperationException>(
                () => consumer.HandleAsync(result, CancellationToken.None));

            exception.Message.ShouldBe("broker nie przyjął");
            deadLetter.Calls.ShouldBe(3);
            counting.Calls.ShouldBe(0);
        }

        private sealed class ThrowingDeadLetter : IDeadLetter
        {
            public int Calls { get; private set; }

            public Task PublishAsync(ConsumeResult<string, string> result, string error, CancellationToken cancellationToken)
            {
                Calls++;
                throw new InvalidOperationException("broker nie przyjął");
            }
        }

        private sealed class IdleProjection : ICatalogProjection
        {
            public Task<bool> ApplyAsync(Guid messageId, CatalogRow row, CancellationToken cancellationToken)
            {
                throw new InvalidOperationException("projekcja nie powinna ruszyć");
            }
        }

        public class CountingConsumer : DispatchProxy
        {
            public int Calls { get; private set; }

            protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
            {
                Calls++;
                return null;
            }
        }
    }
}