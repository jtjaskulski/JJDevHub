using Confluent.Kafka;

using Contact.Contracts;
using Contact.Infrastructure.Read;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Contact.Api.Stream
{
    public sealed class SseConsumer(
        IConsumer<string, string> consumer,
        InquiryStream stream,
        string readConnection,
        ILogger<SseConsumer> logger) : BackgroundService
    {
        public const string GroupName = ContactReadSchema.SseConsumer;

        public static ConsumerConfig CreateConfig(string bootstrap)
        {
            return new ConsumerConfig
            {
                BootstrapServers = bootstrap,
                GroupId = GroupName,
                ClientId = GroupName,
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

            InquiryNotice? notice = InquiryNotices.Read(delivery.Type, delivery.Payload);
            if (notice is null)
            {
                logger.LogWarning("Odrzucono fakt kontaktu {Type}.", delivery.Type);
                consumer.Commit(record);
                return;
            }

            bool fresh = await ContactInbox.RememberAsync(readConnection, GroupName, delivery.MessageId, cancellationToken);
            if (fresh)
            {
                logger.LogInformation("Wysłano zdarzenie {Kind} do {Count} połączeń.", notice.Kind, stream.Publish(notice));
            }

            consumer.Commit(record);
        }
    }
}
