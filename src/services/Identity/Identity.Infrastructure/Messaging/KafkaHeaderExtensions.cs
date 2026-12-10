using System.Globalization;
using System.Text;

using Confluent.Kafka;

using Identity.Application.Ports;
using Identity.Contracts;

namespace Identity.Infrastructure.Messaging
{
    public static class KafkaHeaderExtensions
    {
        public const string ProducerName = "identity-relay";

        public static Headers Create(OutboxDelivery delivery)
        {
            var headers = new Headers();
            Add(headers, MessageHeaders.MessageId, delivery.MessageId.ToString("D"));
            Add(headers, MessageHeaders.MessageType, delivery.Type);
            Add(headers, MessageHeaders.SchemaVersion, delivery.SchemaVersion.ToString(CultureInfo.InvariantCulture));
            AddIfPresent(headers, MessageHeaders.CorrelationId, delivery.CorrelationId);
            AddIfPresent(headers, MessageHeaders.TraceParent, delivery.TraceParent);
            Add(headers, MessageHeaders.Producer, ProducerName);
            return headers;
        }

        public static string? Read(Headers? headers, string name)
        {
            if (headers is null || string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            byte[]? bytes = LastBytes(headers, name);
            if (bytes is null || bytes.Length == 0)
            {
                return null;
            }

            return Encoding.UTF8.GetString(bytes);
        }

        private static byte[]? LastBytes(Headers headers, string name)
        {
            byte[]? found = null;
            foreach (IHeader header in headers)
            {
                if (header.Key == name)
                {
                    found = header.GetValueBytes();
                }
            }

            return found;
        }

        private static void AddIfPresent(Headers headers, string name, string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            Add(headers, name, value);
        }

        private static void Add(Headers headers, string name, string value)
        {
            headers.Add(name, Encoding.UTF8.GetBytes(value));
        }
    }
}
