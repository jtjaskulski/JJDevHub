using System.Text;

using Confluent.Kafka;
using Confluent.Kafka.Admin;

using Learning.Contracts;
using Learning.Infrastructure.Adapters;
using Learning.Infrastructure.Messaging;
using Learning.Relay;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Shouldly;

namespace Learning.Relay.Tests
{
    public sealed class OutboxRelayTests(RelayStack stack) : IClassFixture<RelayStack>
    {
        private const string Trace = "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01";

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Unpublished_row_is_marked_only_after_produce()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await OutboxRows.ResetAsync(stack.Write, cancellationToken);
            FakeTimeProvider clock = Clock();
            Guid messageId = Guid.NewGuid();
            string key = "slug-" + messageId.ToString("N");
            long before = Watermark("learning.catalog");
            await InsertAsync(messageId, "learning.catalog", key, "{\"n\":1}", "corr-1", Trace, null, clock, cancellationToken);

            int published = await PublishAsync(clock, null, cancellationToken);
            OutboxState state = await OutboxRows.ReadAsync(stack.Write, messageId, cancellationToken);
            ConsumeResult<string, string> record = ReadByKey("learning.catalog", key, 1)[0];

            published.ShouldBe(1);
            state.PublishedAt.ShouldBe(clock.GetUtcNow());
            state.Attempts.ShouldBe(0);
            Watermark("learning.catalog").ShouldBe(before + 1);
            record.Message.Key.ShouldBe(key);
            record.Message.Value.Replace(" ", "", StringComparison.Ordinal).ShouldBe("{\"n\":1}");
            Header(record.Message.Headers, MessageHeaders.MessageId).ShouldBe(messageId.ToString("D"));
            Header(record.Message.Headers, MessageHeaders.Producer).ShouldBe(KafkaProducerFactory.Name);
            Header(record.Message.Headers, MessageHeaders.TraceParent).ShouldBe(Trace);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Stopped_broker_leaves_published_at_empty_and_increments_attempts()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await OutboxRows.ResetAsync(stack.Write, cancellationToken);
            FakeTimeProvider clock = Clock();
            Guid messageId = Guid.NewGuid();
            await InsertAsync(messageId, "learning.catalog", "down", "{\"n\":1}", "corr", Trace, null, clock, cancellationToken);

            int published = await PublishAsync(clock, "127.0.0.1:1", cancellationToken);
            OutboxState state = await OutboxRows.ReadAsync(stack.Write, messageId, cancellationToken);

            published.ShouldBe(0);
            state.PublishedAt.ShouldBeNull();
            state.Attempts.ShouldBe(1);
            state.LastError.ShouldNotBeNullOrWhiteSpace();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Empty_traceparent_is_not_sent()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await OutboxRows.ResetAsync(stack.Write, cancellationToken);
            FakeTimeProvider clock = Clock();
            Guid messageId = Guid.NewGuid();
            string key = "blank-" + messageId.ToString("N");
            await InsertAsync(messageId, "learning.catalog", key, "{\"n\":2}", "corr", null, null, clock, cancellationToken);

            await PublishAsync(clock, null, cancellationToken);
            ConsumeResult<string, string> record = ReadByKey("learning.catalog", key, 1)[0];

            record.Message.Headers.Any(header => header.Key == MessageHeaders.TraceParent).ShouldBeFalse();
            Header(record.Message.Headers, MessageHeaders.CorrelationId).ShouldBe("corr");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Same_key_keeps_insert_order()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await OutboxRows.ResetAsync(stack.Write, cancellationToken);
            FakeTimeProvider clock = Clock();
            string key = "order-" + Guid.NewGuid().ToString("N");
            Guid first = Guid.NewGuid();
            Guid second = Guid.NewGuid();
            await InsertAsync(first, "learning.catalog", key, "{\"n\":1}", "corr", null, null, clock, cancellationToken);
            await InsertAsync(second, "learning.catalog", key, "{\"n\":2}", "corr", null, null, clock, cancellationToken);

            int published = await PublishAsync(clock, null, cancellationToken);
            List<ConsumeResult<string, string>> records = ReadByKey("learning.catalog", key, 2);

            published.ShouldBe(2);
            records[0].Message.Value.Replace(" ", "", StringComparison.Ordinal).ShouldBe("{\"n\":1}");
            records[1].Message.Value.Replace(" ", "", StringComparison.Ordinal).ShouldBe("{\"n\":2}");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Locked_row_is_skipped_until_the_lock_ends()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await OutboxRows.ResetAsync(stack.Write, cancellationToken);
            FakeTimeProvider clock = Clock();
            Guid messageId = Guid.NewGuid();
            await InsertAsync(messageId, "learning.catalog", "locked", "{\"n\":1}", "corr", null, null, clock, cancellationToken);
            await using HeldRow held = await OutboxRows.LockAsync(stack.Write, messageId, cancellationToken);

            int skipped = await PublishAsync(clock, null, cancellationToken);
            OutboxState during = await OutboxRows.ReadAsync(stack.Write, messageId, cancellationToken);
            await held.CommitAsync(cancellationToken);
            int sent = await PublishAsync(clock, null, cancellationToken);
            OutboxState after = await OutboxRows.ReadAsync(stack.Write, messageId, cancellationToken);

            skipped.ShouldBe(0);
            during.PublishedAt.ShouldBeNull();
            during.Attempts.ShouldBe(0);
            sent.ShouldBe(1);
            after.PublishedAt.ShouldBe(clock.GetUtcNow());
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Published_row_is_not_sent_again()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await OutboxRows.ResetAsync(stack.Write, cancellationToken);
            FakeTimeProvider clock = Clock();
            Guid messageId = Guid.NewGuid();
            string key = "sent-" + messageId.ToString("N");
            DateTimeOffset already = clock.GetUtcNow().AddDays(-1);
            await InsertAsync(messageId, "learning.catalog", key, "{\"n\":1}", "corr", null, already, clock, cancellationToken);
            long before = Watermark("learning.catalog");

            int published = await PublishAsync(clock, null, cancellationToken);
            OutboxState state = await OutboxRows.ReadAsync(stack.Write, messageId, cancellationToken);

            published.ShouldBe(0);
            state.PublishedAt.ShouldBe(already);
            state.Attempts.ShouldBe(0);
            Watermark("learning.catalog").ShouldBe(before);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Published_rows_older_than_seven_days_are_deleted()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await OutboxRows.ResetAsync(stack.Write, cancellationToken);
            FakeTimeProvider clock = Clock();
            Guid oldId = Guid.NewGuid();
            Guid recentId = Guid.NewGuid();
            await InsertAsync(oldId, "learning.catalog", "old", "{\"n\":1}", "corr", null, clock.GetUtcNow().AddDays(-8), clock, cancellationToken);
            await InsertAsync(recentId, "learning.catalog", "recent", "{\"n\":1}", "corr", null, clock.GetUtcNow().AddDays(-1), clock, cancellationToken);

            await PublishAsync(clock, null, cancellationToken);

            (await OutboxRows.ExistsAsync(stack.Write, oldId, cancellationToken)).ShouldBeFalse();
            (await OutboxRows.ExistsAsync(stack.Write, recentId, cancellationToken)).ShouldBeTrue();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Unknown_topic_is_not_created()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await OutboxRows.ResetAsync(stack.Write, cancellationToken);
            FakeTimeProvider clock = Clock();
            Guid messageId = Guid.NewGuid();
            await InsertAsync(messageId, "typo.topic", "typo", "{\"n\":1}", "corr", null, null, clock, cancellationToken);

            int published = await PublishAsync(clock, null, cancellationToken);
            OutboxState state = await OutboxRows.ReadAsync(stack.Write, messageId, cancellationToken);
            using IAdminClient admin = new AdminClientBuilder(new AdminClientConfig
            {
                BootstrapServers = stack.Bootstrap,
                AllowAutoCreateTopics = false,
            }).Build();

            published.ShouldBe(0);
            state.PublishedAt.ShouldBeNull();
            state.Attempts.ShouldBe(1);
            Unknown(admin).ShouldBe(ErrorCode.UnknownTopicOrPart);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Batch_publishes_at_most_one_hundred_rows()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await OutboxRows.ResetAsync(stack.Write, cancellationToken);
            FakeTimeProvider clock = Clock();
            string key = "batch-" + Guid.NewGuid().ToString("N");
            long before = Watermark("learning.catalog");
            for (int index = 0; index < 101; index++)
            {
                await InsertAsync(
                    Guid.NewGuid(),
                    "learning.catalog",
                    key,
                    "{\"n\":" + index.ToString(System.Globalization.CultureInfo.InvariantCulture) + "}",
                    "corr",
                    null,
                    null,
                    clock,
                    cancellationToken);
            }

            int first = await PublishAsync(clock, null, cancellationToken);
            long afterFirst = await OutboxRows.CountUnpublishedAsync(stack.Write, key, cancellationToken);
            int second = await PublishAsync(clock, null, cancellationToken);
            long afterSecond = await OutboxRows.CountUnpublishedAsync(stack.Write, key, cancellationToken);

            first.ShouldBe(100);
            afterFirst.ShouldBe(1);
            second.ShouldBe(1);
            afterSecond.ShouldBe(0);
            Watermark("learning.catalog").ShouldBe(before + 101);
        }

        private async Task<int> PublishAsync(TimeProvider clock, string? bootstrap, CancellationToken cancellationToken)
        {
            using IProducer<string, string> producer = KafkaProducerFactory.Create(bootstrap ?? stack.Bootstrap);
            var publisher = new OutboxPublisher(
                new PostgresOutboxReader(stack.Write),
                new KafkaOutboxProducer(producer),
                new PublishResilience(new RelayResilienceOptions(), clock),
                clock,
                NullLogger<OutboxPublisher>.Instance,
                TimeSpan.FromMilliseconds(500));
            return await publisher.PublishOnceAsync(cancellationToken);
        }

        private async Task InsertAsync(
            Guid messageId,
            string topic,
            string key,
            string payload,
            string? correlationId,
            string? traceParent,
            DateTimeOffset? publishedAt,
            TimeProvider clock,
            CancellationToken cancellationToken)
        {
            await OutboxRows.InsertAsync(
                stack.Write,
                messageId,
                topic,
                key,
                payload,
                correlationId,
                traceParent,
                publishedAt,
                clock.GetUtcNow(),
                cancellationToken);
        }

        private long Watermark(string topic)
        {
            using var consumer = new ConsumerBuilder<string, string>(new ConsumerConfig
            {
                BootstrapServers = stack.Bootstrap,
                GroupId = "relay-watermark-" + Guid.NewGuid().ToString("N"),
                EnableAutoCommit = false,
            }).Build();
            using IAdminClient admin = new AdminClientBuilder(new AdminClientConfig
            {
                BootstrapServers = stack.Bootstrap,
                AllowAutoCreateTopics = false,
            }).Build();
            Metadata metadata = admin.GetMetadata(topic, TimeSpan.FromSeconds(30));
            long total = 0;
            foreach (PartitionMetadata partition in metadata.Topics.Single(item => item.Topic == topic).Partitions)
            {
                WatermarkOffsets offsets = consumer.QueryWatermarkOffsets(
                    new TopicPartition(topic, new Partition(partition.PartitionId)),
                    TimeSpan.FromSeconds(30));
                total += offsets.High.Value;
            }

            return total;
        }

        private List<ConsumeResult<string, string>> ReadByKey(string topic, string key, int count)
        {
            var config = new ConsumerConfig
            {
                BootstrapServers = stack.Bootstrap,
                GroupId = "relay-" + Guid.NewGuid().ToString("N"),
                AutoOffsetReset = AutoOffsetReset.Earliest,
                EnableAutoCommit = false,
                AllowAutoCreateTopics = false,
            };
            using var consumer = new ConsumerBuilder<string, string>(config).Build();
            consumer.Subscribe(topic);
            var found = new List<ConsumeResult<string, string>>();
            DateTimeOffset deadline = DateTimeOffset.UtcNow.AddSeconds(30);
            while (found.Count < count && DateTimeOffset.UtcNow < deadline)
            {
                ConsumeResult<string, string>? result = consumer.Consume(TimeSpan.FromSeconds(1));
                if (result is null || result.Message.Key != key)
                {
                    continue;
                }

                found.Add(result);
            }

            found.Count.ShouldBe(count);
            return found;
        }

        private static FakeTimeProvider Clock()
        {
            return new FakeTimeProvider(new DateTimeOffset(2026, 12, 10, 1, 2, 3, TimeSpan.Zero));
        }

        private static string Header(Headers headers, string name)
        {
            byte[]? bytes = headers.GetLastBytes(name);
            bytes.ShouldNotBeNull();
            return Encoding.UTF8.GetString(bytes);
        }

        private static ErrorCode Unknown(IAdminClient admin)
        {
            try
            {
                Metadata metadata = admin.GetMetadata("typo.topic", TimeSpan.FromSeconds(30));
                return metadata.Topics.Single(topic => topic.Topic == "typo.topic").Error.Code;
            }
            catch (KafkaException exception)
            {
                return exception.Error.Code;
            }
        }
    }
}