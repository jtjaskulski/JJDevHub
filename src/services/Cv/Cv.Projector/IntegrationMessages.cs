using System.Globalization;
using System.Text;
using System.Text.Json;

using Confluent.Kafka;

using Cv.Infrastructure.Read;

using JJDevHub.Shared.Kernel;

using Learning.Contracts;
using Learning.Contracts.Integration;

namespace Cv.Projector
{
    public static class IntegrationMessages
    {
        public static IntegrationRead Read(ConsumeResult<string, string>? record)
        {
            if (!TryMessage(record, out Message<string, string>? message) || message is null)
            {
                return new IntegrationRead(false, null, null);
            }

            Guid? messageId = ReadMessageId(message.Headers);
            if (messageId is null)
            {
                return new IntegrationRead(false, null, null);
            }

            return new IntegrationRead(true, messageId, TechnologyOrNull(message));
        }

        private static bool TryMessage(ConsumeResult<string, string>? record, out Message<string, string>? message)
        {
            message = null;
            if (record is null || record.Topic != KafkaTopics.Integration)
            {
                return false;
            }

            message = record.Message;
            return message is not null;
        }

        private static TechnologyCopy? TechnologyOrNull(Message<string, string> message)
        {
            if (!TryState(message, out IntegrationStateV1? state) || state is null)
            {
                return null;
            }

            if (state.Slug != message.Key)
            {
                return null;
            }

            if (state.StateVersion < 1)
            {
                return null;
            }

            if (state.Kind != IntegrationStateV1.TechnologyKind)
            {
                return null;
            }

            return new TechnologyCopy(state.Slug, state.NamePl, state.NameEn, state.Deleted, state.StateVersion);
        }

        private static bool TryState(Message<string, string> message, out IntegrationStateV1? state)
        {
            state = null;
            if (string.IsNullOrWhiteSpace(message.Value) || string.IsNullOrWhiteSpace(message.Key))
            {
                return false;
            }

            if (Header(message.Headers, MessageHeaders.MessageType) != EventName.For<IntegrationStateV1>())
            {
                return false;
            }

            if (!int.TryParse(Header(message.Headers, MessageHeaders.SchemaVersion), NumberStyles.None, CultureInfo.InvariantCulture, out int schema) || schema != 1)
            {
                return false;
            }

            try
            {
                state = ContractJson.Deserialize<IntegrationStateV1>(message.Value);
                return true;
            }
            catch (JsonException)
            {
                return false;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        private static Guid? ReadMessageId(Headers? headers)
        {
            if (!Guid.TryParse(Header(headers, MessageHeaders.MessageId), out Guid messageId) || messageId == Guid.Empty)
            {
                return null;
            }

            return messageId;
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