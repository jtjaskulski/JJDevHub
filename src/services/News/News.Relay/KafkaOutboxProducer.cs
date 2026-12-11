using System.Globalization;
using System.Text;

using Confluent.Kafka;

using News.Application.Ports;
using News.Contracts;

namespace News.Relay
{
    public sealed class KafkaOutboxProducer(IProducer<string, string> producer) : IOutboxProducer
    {
        public const string Name = "news-relay";

        public async Task ProduceAsync(OutboxDelivery delivery, CancellationToken cancellationToken)
        {
            var headers = new Headers();
            Add(headers, MessageHeaders.MessageId, delivery.MessageId.ToString("D"));
            Add(headers, MessageHeaders.MessageType, delivery.Type);
            Add(headers, MessageHeaders.SchemaVersion, delivery.SchemaVersion.ToString(CultureInfo.InvariantCulture));
            Add(headers, MessageHeaders.Producer, Name);
            Add(headers, MessageHeaders.StreamVersion, delivery.StreamVersion.ToString(CultureInfo.InvariantCulture));
            if (!string.IsNullOrWhiteSpace(delivery.CorrelationId))
            {
                Add(headers, MessageHeaders.CorrelationId, delivery.CorrelationId);
            }

            await producer.ProduceAsync(
                delivery.Topic,
                new Message<string, string>
                {
                    Key = delivery.Key,
                    Value = delivery.Payload,
                    Headers = headers,
                },
                cancellationToken);
        }

        private static void Add(Headers headers, string name, string value)
        {
            headers.Add(name, Encoding.UTF8.GetBytes(value));
        }
    }
}