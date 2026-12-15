using Confluent.Kafka;

using Cv.Contracts;
using Cv.Infrastructure.Read;

using Microsoft.Extensions.Logging;

namespace Cv.Projector
{
    public sealed class SectionConsumer(
        IConsumer<string, string> consumer,
        string readConnection,
        ILogger<SectionConsumer> logger) : BackgroundService
    {
        public static async Task<bool> ApplyAsync(
            string connectionString,
            ConsumeResult<string, string> record,
            CancellationToken cancellationToken)
        {
            if (record.Topic != KafkaTopics.Sections)
            {
                return true;
            }

            SectionRead? read = SectionMessages.Read(record);
            if (read is null)
            {
                return false;
            }

            return await SectionDocumentStore.SaveAsync(
                connectionString,
                read.MessageId,
                read.Key,
                read.Type,
                read.Payload,
                read.StreamVersion,
                cancellationToken);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            consumer.Subscribe(KafkaTopics.Sections);
            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    ConsumeResult<string, string> record;
                    try
                    {
                        record = consumer.Consume(stoppingToken);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }

                    await HandleAsync(record, stoppingToken);
                }
            }
            finally
            {
                consumer.Close();
            }
        }

        private async Task HandleAsync(ConsumeResult<string, string> record, CancellationToken cancellationToken)
        {
            if (record.Message is null)
            {
                consumer.Commit(record);
                return;
            }

            bool saved = await ApplyAsync(readConnection, record, cancellationToken);
            if (!saved)
            {
                logger.LogWarning("cv.projector.reject {Key}", record.Message.Key);
            }

            consumer.Commit(record);
        }
    }
}