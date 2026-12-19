using Contact.Application.Ports;
using Contact.Relay;

using Microsoft.Extensions.Logging.Abstractions;

using Shouldly;

namespace Contact.Relay.Tests
{
    public sealed class ContactOutboxPublisherTests
    {
        [Fact]
        public async Task Empty_batch_does_not_produce()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var reader = new Reader([]);
            var producer = new Producer();
            var publisher = new ContactOutboxPublisher(reader, producer, TimeProvider.System, NullLogger<ContactOutboxPublisher>.Instance);

            int published = await publisher.PublishOnceAsync(cancellationToken);

            published.ShouldBe(0);
            producer.Calls.ShouldBe(0);
            reader.Batch.Published.ShouldBe(0);
        }

        [Fact]
        public async Task Batch_with_a_row_publishes_and_marks_published()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var delivery = new OutboxDelivery(1, Guid.CreateVersion7(), "contact.integration", "key", "contact.student-inquiry-received.v1", 1, "{}", null, null);
            var reader = new Reader([delivery]);
            var producer = new Producer();
            var publisher = new ContactOutboxPublisher(reader, producer, TimeProvider.System, NullLogger<ContactOutboxPublisher>.Instance);

            int published = await publisher.PublishOnceAsync(cancellationToken);

            published.ShouldBe(1);
            producer.Calls.ShouldBe(1);
            reader.Batch.Published.ShouldBe(1);
            reader.Deletes.ShouldBe(1);
        }

        private sealed class Reader(IReadOnlyList<OutboxDelivery> rows) : IOutboxReader
        {
            public int Deletes { get; private set; }

            public Batch Batch { get; } = new(rows);

            public Task DeletePublishedBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Deletes++;
                return Task.CompletedTask;
            }

            public Task<IOutboxBatch> LockUnpublishedAsync(CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return Task.FromResult<IOutboxBatch>(Batch);
            }
        }

        private sealed class Batch(IReadOnlyList<OutboxDelivery> rows) : IOutboxBatch
        {
            public IReadOnlyList<OutboxDelivery> Rows { get; } = rows;

            public int Published { get; private set; }

            public Task MarkPublishedAsync(DateTimeOffset publishedAt, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Published++;
                return Task.CompletedTask;
            }

            public Task RecordFailureAsync(string error, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return Task.CompletedTask;
            }

            public ValueTask DisposeAsync()
            {
                return ValueTask.CompletedTask;
            }
        }

        private sealed class Producer : IOutboxProducer
        {
            public int Calls { get; private set; }

            public Task ProduceAsync(OutboxDelivery delivery, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Calls++;
                return Task.CompletedTask;
            }
        }
    }
}