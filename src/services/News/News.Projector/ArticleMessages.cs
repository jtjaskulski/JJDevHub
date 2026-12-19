using System.Globalization;
using System.Text;

using Confluent.Kafka;

using News.Contracts;

namespace News.Projector
{
    public static class ArticleMessages
    {
        public static bool TryRead(ConsumeResult<string, string>? record, out ArticleMessage? message)
        {
            message = null;
            if (record?.Message is not Message<string, string> kafkaMessage)
            {
                return false;
            }

            Headers? headers = kafkaMessage.Headers;
            if (!Guid.TryParse(Read(headers, MessageHeaders.MessageId), out Guid messageId) || messageId == Guid.Empty)
            {
                return false;
            }

            string? type = Read(headers, MessageHeaders.MessageType);
            if (!int.TryParse(Read(headers, MessageHeaders.SchemaVersion), NumberStyles.None, CultureInfo.InvariantCulture, out int schema) || schema < 1)
            {
                return false;
            }

            if (!int.TryParse(Read(headers, MessageHeaders.StreamVersion), NumberStyles.None, CultureInfo.InvariantCulture, out int streamVersion) || streamVersion < 1)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(type) || string.IsNullOrWhiteSpace(kafkaMessage.Key) || string.IsNullOrWhiteSpace(kafkaMessage.Value))
            {
                return false;
            }

            message = new ArticleMessage(messageId, kafkaMessage.Key, type, kafkaMessage.Value, streamVersion);
            return true;
        }

        private static string? Read(Headers? headers, string name)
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