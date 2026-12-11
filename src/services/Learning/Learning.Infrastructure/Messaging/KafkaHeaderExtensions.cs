using System.Globalization;
using System.Text;

using Confluent.Kafka;

using Learning.Application.Ports;
using Learning.Contracts;

namespace Learning.Infrastructure.Messaging
{
    public static class KafkaHeaderExtensions
    {
        public static Headers Create(OutboxDelivery delivery)
        {
            var headers = new Headers();
            Add(headers, MessageHeaders.MessageId, delivery.MessageId.ToString("D"));
            Add(headers, MessageHeaders.MessageType, delivery.Type);
            Add(headers, MessageHeaders.SchemaVersion, delivery.SchemaVersion.ToString(CultureInfo.InvariantCulture));
            AddIfPresent(headers, MessageHeaders.CorrelationId, delivery.CorrelationId);
            Add(headers, MessageHeaders.Producer, KafkaProducerFactory.Name);
            var trace = new Dictionary<string, string>(StringComparer.Ordinal);
            KafkaTracePropagation.Copy(delivery.TraceParent, trace);
            foreach (KeyValuePair<string, string> pair in trace)
            {
                Add(headers, pair.Key, pair.Value);
            }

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

        public static Dictionary<string, string> ReadAll(Headers? headers)
        {
            var carrier = new Dictionary<string, string>(StringComparer.Ordinal);
            if (headers is null)
            {
                return carrier;
            }

            foreach (IHeader header in headers)
            {
                byte[]? bytes = header.GetValueBytes();
                if (bytes is null || bytes.Length == 0 || string.IsNullOrWhiteSpace(header.Key))
                {
                    continue;
                }

                carrier[header.Key] = Encoding.UTF8.GetString(bytes);
            }

            return carrier;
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