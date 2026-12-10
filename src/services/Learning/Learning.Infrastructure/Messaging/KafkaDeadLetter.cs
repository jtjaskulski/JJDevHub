using System.Text;

using Confluent.Kafka;

namespace Learning.Infrastructure.Messaging
{
    public sealed class KafkaDeadLetter(IProducer<string, string> producer) : IDeadLetter
    {
        public const string Topic = "learning.catalog.dlq";

        public const string ErrorHeader = "error";

        public const int ErrorLimit = 1024;

        public async Task PublishAsync(ConsumeResult<string, string> result, string error, CancellationToken cancellationToken)
        {
            var message = new Message<string, string>
            {
                Key = result.Message.Key ?? "",
                Value = result.Message.Value ?? "",
                Headers = Copy(result.Message.Headers, error),
            };
            await producer.ProduceAsync(Topic, message, cancellationToken);
        }

        private static Headers Copy(Headers? source, string error)
        {
            var headers = new Headers();
            if (source is not null)
            {
                foreach (IHeader header in source)
                {
                    headers.Add(header.Key, header.GetValueBytes());
                }
            }

            headers.Add(ErrorHeader, Encoding.UTF8.GetBytes(Trim(error)));
            return headers;
        }

        private static string Trim(string error)
        {
            if (string.IsNullOrWhiteSpace(error))
            {
                return "error";
            }

            if (error.Length > ErrorLimit)
            {
                return error[..ErrorLimit];
            }

            return error;
        }
    }
}