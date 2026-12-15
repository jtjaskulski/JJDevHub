using System.Globalization;
using System.Text;

using Confluent.Kafka;

using Contact.Application.Ports;
using Contact.Contracts;

namespace Contact.Infrastructure.Messaging
{
    public sealed class KafkaInquiryProducer(IProducer<string, string> producer) : IOutboxProducer
    {
        public const string ProducerName = "contact-relay";

        public async Task ProduceAsync(OutboxDelivery delivery, CancellationToken cancellationToken)
        {
            var message = new Message<string, string>
            {
                Key = delivery.Key,
                Value = delivery.Payload,
                Headers = HeadersOf(delivery),
            };
            await producer.ProduceAsync(delivery.Topic, message, cancellationToken);
        }

        private static Headers HeadersOf(OutboxDelivery delivery)
        {
            var headers = new Headers
            {
                { MessageHeaders.MessageId, Encoding.UTF8.GetBytes(delivery.MessageId.ToString("D")) },
                { MessageHeaders.MessageType, Encoding.UTF8.GetBytes(delivery.Type) },
                { MessageHeaders.SchemaVersion, Encoding.UTF8.GetBytes(delivery.SchemaVersion.ToString(CultureInfo.InvariantCulture)) },
                { MessageHeaders.Producer, Encoding.UTF8.GetBytes(ProducerName) },
            };
            Add(headers, MessageHeaders.CorrelationId, delivery.CorrelationId);
            Add(headers, MessageHeaders.TraceParent, delivery.TraceParent);
            return headers;
        }

        private static void Add(Headers headers, string name, string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            headers.Add(name, Encoding.UTF8.GetBytes(value));
        }
    }
}