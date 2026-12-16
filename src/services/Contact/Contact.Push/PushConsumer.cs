using Confluent.Kafka;

using Contact.Application.Push;
using Contact.Application.UseCases.Handlers;
using Contact.Contracts;
using Contact.Infrastructure.Read;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Contact.Push
{
    public sealed class PushConsumer(
        IConsumer<string, string> consumer,
        IServiceScopeFactory scopes,
        ILogger<PushConsumer> logger) : BackgroundService
    {
        public const string Group = "contact-push";

        public static ConsumerConfig CreateConfig(string bootstrap)
        {
            return new ConsumerConfig
            {
                BootstrapServers = bootstrap,
                GroupId = Group,
                ClientId = Group,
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
                    ConsumeResult<string, string>? record = Next(stoppingToken);
                    if (record is null)
                    {
                        break;
                    }

                    await DeliverAsync(record, stoppingToken);
                }
            }
            finally
            {
                consumer.Close();
            }
        }

        private ConsumeResult<string, string>? Next(CancellationToken stoppingToken)
        {
            try
            {
                return consumer.Consume(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return null;
            }
        }

        private async Task DeliverAsync(ConsumeResult<string, string> record, CancellationToken stoppingToken)
        {
            int delaySeconds = 1;
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await DispatchAsync(record, stoppingToken);
                    consumer.Commit(record);
                    return;
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception exception)
                {
                    logger.LogError(exception, "Wysyłka pusha nie doszła.");
                    await Task.Delay(TimeSpan.FromSeconds(delaySeconds), stoppingToken);
                    delaySeconds = Math.Min(delaySeconds * 2, 30);
                }
            }
        }

        private async Task DispatchAsync(ConsumeResult<string, string> record, CancellationToken cancellationToken)
        {
            if (!InquiryMessages.TryRead(record, out InquiryDelivery? delivery) || delivery is null)
            {
                logger.LogWarning("Odrzucono fakt kontaktu.");
                return;
            }

            await using AsyncServiceScope scope = scopes.CreateAsyncScope();
            DeliverPushHandler handler = scope.ServiceProvider.GetRequiredService<DeliverPushHandler>();
            bool known = await handler.HandleAsync(
                new PushFact(delivery.MessageId, delivery.Type, delivery.Payload),
                cancellationToken);
            if (!known)
            {
                logger.LogWarning("Odrzucono fakt kontaktu {Type}.", delivery.Type);
            }
        }
    }
}