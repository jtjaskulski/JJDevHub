using System.Text;

using Confluent.Kafka;

using Learning.Application.Ports;
using Learning.Contracts;
using Learning.Infrastructure.Messaging;

using Shouldly;

namespace Learning.Relay.Tests
{
    public sealed class KafkaRelayTests
    {
        [Fact]
        public void Headers_skip_blank_traceparent_and_correlation()
        {
            OutboxDelivery blank = Delivery(traceParent: "  ", correlationId: "");
            OutboxDelivery missing = Delivery(traceParent: null, correlationId: null);

            string[] blankNames = Names(KafkaHeaderExtensions.Create(blank));
            string[] missingNames = Names(KafkaHeaderExtensions.Create(missing));

            blankNames.ShouldBe(NamesWithoutOptional());
            missingNames.ShouldBe(NamesWithoutOptional());
            blankNames.ShouldNotContain(MessageHeaders.TraceParent);
            missingNames.ShouldNotContain(MessageHeaders.TraceParent);
        }

        [Fact]
        public void Headers_copy_traceparent_message_and_producer()
        {
            Guid messageId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
            OutboxDelivery delivery = Delivery(
                messageId,
                traceParent: "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01",
                correlationId: "corr-1",
                schemaVersion: 3);
            Headers headers = KafkaHeaderExtensions.Create(delivery);

            Names(headers).ShouldBe(
            [
                MessageHeaders.MessageId,
                MessageHeaders.MessageType,
                MessageHeaders.SchemaVersion,
                MessageHeaders.CorrelationId,
                MessageHeaders.Producer,
                MessageHeaders.TraceParent,
            ]);
            Text(headers, MessageHeaders.MessageId).ShouldBe(messageId.ToString("D"));
            Text(headers, MessageHeaders.MessageType).ShouldBe(delivery.Type);
            Text(headers, MessageHeaders.SchemaVersion).ShouldBe("3");
            Text(headers, MessageHeaders.CorrelationId).ShouldBe("corr-1");
            Text(headers, MessageHeaders.Producer).ShouldBe(KafkaProducerFactory.Name);
            Text(headers, MessageHeaders.TraceParent).ShouldBe(delivery.TraceParent);
        }

        [Fact]
        public void Producer_is_idempotent_and_waits_for_all_replicas()
        {
            ProducerConfig config = KafkaProducerFactory.CreateConfig("localhost:9092");

            config.EnableIdempotence.ShouldBe(true);
            config.Acks.ShouldBe(Acks.All);
            config.LingerMs.ShouldBe(5);
            config.CompressionType.ShouldBe(CompressionType.Zstd);
            config.AllowAutoCreateTopics.ShouldBe(false);
            config.MessageTimeoutMs.ShouldBe(KafkaProducerFactory.MessageTimeoutMs);
            KafkaProducerFactory.MessageTimeoutMs.ShouldBeLessThan(60_000);
            KafkaProducerFactory.Name.ShouldBe("learning-relay");
        }

        [Fact]
        public void Producer_rejects_blank_bootstrap()
        {
            Should.Throw<InvalidOperationException>(() => KafkaProducerFactory.CreateConfig("  "));
        }

        private static OutboxDelivery Delivery(
            Guid? messageId = null,
            string? traceParent = null,
            string? correlationId = "corr",
            int schemaVersion = 1)
        {
            return new OutboxDelivery(
                1,
                messageId ?? Guid.Parse("11111111-2222-3333-4444-555555555555"),
                "learning.catalog",
                "dotnet",
                "learning.course-published.v1",
                schemaVersion,
                "{\"n\":1}",
                correlationId,
                traceParent);
        }

        private static string[] NamesWithoutOptional()
        {
            return
            [
                MessageHeaders.MessageId,
                MessageHeaders.MessageType,
                MessageHeaders.SchemaVersion,
                MessageHeaders.Producer,
            ];
        }

        private static string[] Names(Headers headers)
        {
            return headers.Select(header => header.Key).ToArray();
        }

        private static string Text(Headers headers, string name)
        {
            byte[]? bytes = headers.GetLastBytes(name);
            bytes.ShouldNotBeNull();
            return Encoding.UTF8.GetString(bytes);
        }
    }
}