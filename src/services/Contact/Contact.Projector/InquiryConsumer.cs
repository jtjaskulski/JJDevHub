using Confluent.Kafka;

using Contact.Contracts;
using Contact.Infrastructure.Read;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Contact.Projector
{
    public sealed class InquiryConsumer(
        IConsumer<string, string> consumer,
        string readConnection,
        ILogger<InquiryConsumer> logger) : BackgroundService
    {
        public static ConsumerConfig CreateConfig(string bootstrap)
        {
            return new ConsumerConfig
            {
                BootstrapServers = bootstrap,
                GroupId = ContactReadSchema.ProjectorConsumer,
                ClientId = ContactReadSchema.ProjectorConsumer,
                EnableAutoCommit = false,
                EnableAutoOffsetStore = false,
                AutoOffsetReset = AutoOffsetReset.Earliest,
                AllowAutoCreateTopics = false,
            };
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
            if (!InquiryMessages.TryRead(record, out InquiryDelivery? delivery) || delivery is null)
            {
                logger.LogWarning("Odrzucono fakt kontaktu.");
                consumer.Commit(record);
                return;
            }

            if (!InquiryDocuments.IsKnown(delivery.Type))
            {
                logger.LogWarning("Odrzucono fakt kontaktu {Type}.", delivery.Type);
                consumer.Commit(record);
                return;
            }

            bool saved = await InquiryDocuments.SaveAsync(readConnection, delivery, cancellationToken);
            if (!saved)
            {
                logger.LogWarning("Odrzucono fakt kontaktu {Type}.", delivery.Type);
            }

            consumer.Commit(record);
        }
    }
}
