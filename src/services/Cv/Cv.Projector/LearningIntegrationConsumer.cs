using Confluent.Kafka;

using Cv.Infrastructure.Read;

using Learning.Contracts;

namespace Cv.Projector
{
    public sealed class LearningIntegrationConsumer(
        IConsumer<string, string> consumer,
        string readConnection) : BackgroundService
    {
        public static async Task ApplyAsync(
            string connectionString,
            ConsumeResult<string, string> record,
            CancellationToken cancellationToken)
        {
            IntegrationRead read = IntegrationMessages.Read(record);
            if (!read.Persist || read.MessageId is null)
            {
                return;
            }

            await TechnologyCopyStore.SaveAsync(connectionString, read.MessageId.Value, read.Copy, cancellationToken);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            consumer.Subscribe(KafkaTopics.Integration);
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
                return;
            }

            await ApplyAsync(readConnection, record, cancellationToken);
            consumer.Commit(record);
        }
    }
}