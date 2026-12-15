using System.Globalization;
using System.Text;

using Confluent.Kafka;

using Cv.Contracts;

namespace Cv.Projector
{
    public static class SectionMessages
    {
        public static SectionRead? Read(ConsumeResult<string, string>? record)
        {
            if (record?.Topic != KafkaTopics.Sections || record.Message is not Message<string, string> message)
            {
                return null;
            }

            if (!Guid.TryParse(Header(message.Headers, MessageHeaders.MessageId), out Guid messageId) || messageId == Guid.Empty)
            {
                return null;
            }

            string? type = Header(message.Headers, MessageHeaders.MessageType);
            if (!int.TryParse(Header(message.Headers, MessageHeaders.SchemaVersion), NumberStyles.None, CultureInfo.InvariantCulture, out int schema) || schema < 1)
            {
                return null;
            }

            if (!int.TryParse(Header(message.Headers, MessageHeaders.StreamVersion), NumberStyles.None, CultureInfo.InvariantCulture, out int streamVersion) || streamVersion < 1)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(type) || string.IsNullOrWhiteSpace(message.Key) || string.IsNullOrWhiteSpace(message.Value))
            {
                return null;
            }

            return new SectionRead(messageId, message.Key, type, message.Value, streamVersion);
        }

        private static string? Header(Headers? headers, string name)
        {
            if (headers is null)
            {
                return null;
            }

            byte[]? bytes = null;
            foreach (IHeader header in headers)
            {
                if (header.Key == name)
                {
                    bytes = header.GetValueBytes();
                }
            }

            if (bytes is null || bytes.Length == 0)
            {
                return null;
            }

            return Encoding.UTF8.GetString(bytes);
        }
    }
}