using Learning.Application.Ports;
using Learning.Relay;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Shouldly;

namespace Learning.Relay.Tests
{
    public sealed class OutboxPublisherTests
    {
        [Fact]
        public async Task Failed_produce_does_not_mark_published_at()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var reader = new ScriptedOutbox();
            var producer = new RecordingProducer { FailKey = "later" };
            reader.Batches.Enqueue([Row("first", 1), Row("later", 2)]);
            OutboxPublisher publisher = Publisher(reader, producer, Clock());

            int published = await publisher.PublishOnceAsync(cancellationToken);

            published.ShouldBe(0);
            producer.Keys.ShouldBe(["first", "later"]);
            reader.PublishedAt.ShouldBeEmpty();
            reader.Errors.ShouldBe(["broker nie przyjął"]);
        }

        [Fact]
        public async Task Rows_are_produced_in_reader_order_and_marked_with_the_clock()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var reader = new ScriptedOutbox();
            var producer = new RecordingProducer();
            FakeTimeProvider clock = Clock();
            reader.Batches.Enqueue([Row("m", 2), Row("a", 1)]);
            OutboxPublisher publisher = Publisher(reader, producer, clock);

            int published = await publisher.PublishOnceAsync(cancellationToken);

            published.ShouldBe(2);
            producer.Keys.ShouldBe(["m", "a"]);
            reader.PublishedAt.ShouldBe([clock.GetUtcNow()]);
            reader.Cutoffs.ShouldBe([clock.GetUtcNow() - OutboxPublisher.Retention]);
            reader.Errors.ShouldBeEmpty();
        }

        [Fact]
        public async Task Cancellation_does_not_record_an_attempt()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var reader = new ScriptedOutbox();
            var producer = new RecordingProducer { Cancel = true };
            reader.Batches.Enqueue([Row("dotnet", 1)]);
            OutboxPublisher publisher = Publisher(reader, producer, Clock());

            await Should.ThrowAsync<OperationCanceledException>(
                () => publisher.PublishOnceAsync(cancellationToken));

            reader.PublishedAt.ShouldBeEmpty();
            reader.Errors.ShouldBeEmpty();
        }

        private static FakeTimeProvider Clock()
        {
            return new FakeTimeProvider(new DateTimeOffset(2026, 12, 10, 3, 4, 5, TimeSpan.Zero));
        }

        private static OutboxPublisher Publisher(ScriptedOutbox reader, RecordingProducer producer, FakeTimeProvider clock)
        {
            return new OutboxPublisher(
                reader,
                producer,
                new PublishResilience(new RelayResilienceOptions(), clock),
                clock,
                NullLogger<OutboxPublisher>.Instance,
                TimeSpan.FromMilliseconds(500));
        }

        private static OutboxDelivery Row(string key, long id)
        {
            return new OutboxDelivery(
                id,
                Guid.NewGuid(),
                "learning.catalog",
                key,
                "learning.course-published.v1",
                1,
                "{\"n\":1}",
                "corr",
                null);
        }
    }
}