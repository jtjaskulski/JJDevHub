using System.Globalization;
using System.Text;

using Confluent.Kafka;

using Contact.Contracts;

namespace Contact.Infrastructure.Read
{
    public static class InquiryMessages
    {
        public static bool TryRead(ConsumeResult<string, string>? record, out InquiryDelivery? delivery)
        {
            delivery = null;
            if (record?.Message is not Message<string, string> kafkaMessage)
            {
                return false;
            }

            if (!Guid.TryParse(Read(kafkaMessage.Headers, MessageHeaders.MessageId), out Guid messageId) || messageId == Guid.Empty)
            {
                return false;
            }

            string? type = Read(kafkaMessage.Headers, MessageHeaders.MessageType);
            if (string.IsNullOrWhiteSpace(type))
            {
                return false;
            }

            if (!int.TryParse(Read(kafkaMessage.Headers, MessageHeaders.SchemaVersion), NumberStyles.None, CultureInfo.InvariantCulture, out int schema) || schema < 1)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(kafkaMessage.Key) || string.IsNullOrWhiteSpace(kafkaMessage.Value))
            {
                return false;
            }

            delivery = new InquiryDelivery(messageId, kafkaMessage.Key, type, kafkaMessage.Value, schema);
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
