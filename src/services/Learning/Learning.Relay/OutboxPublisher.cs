using Learning.Application.Ports;
using Learning.Infrastructure.Messaging;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Learning.Relay
{
    public sealed class OutboxPublisher(
        IOutboxReader reader,
        IOutboxProducer producer,
        TimeProvider clock,
        ILogger<OutboxPublisher> logger,
        TimeSpan pollInterval) : BackgroundService
    {
        public static TimeSpan Retention => TimeSpan.FromDays(7);

        public async Task<int> PublishOnceAsync(CancellationToken cancellationToken)
        {
            await reader.DeletePublishedBeforeAsync(clock.GetUtcNow() - Retention, cancellationToken);
            await using IOutboxBatch batch = await reader.LockUnpublishedAsync(cancellationToken);
            if (batch.Rows.Count == 0)
            {
                return 0;
            }

            try
            {
                foreach (OutboxDelivery delivery in batch.Rows)
                {
                    await producer.ProduceAsync(delivery, cancellationToken);
                }

                DateTimeOffset publishedAt = clock.GetUtcNow();
                await batch.MarkPublishedAsync(publishedAt, cancellationToken);
                LogPublished(batch.Rows);
                return batch.Rows.Count;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                await batch.RecordFailureAsync(ErrorText(exception), cancellationToken);
                logger.LogWarning(exception, "Nie wysłano partii outboxa.");
                return 0;
            }
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                int published = 0;
                try
                {
                    published = await PublishOnceAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    logger.LogError(exception, "Pętla relayu nie skończyła obiegu.");
                }

                if (published > 0)
                {
                    continue;
                }

                try
                {
                    await Task.Delay(pollInterval, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }

        private static string ErrorText(Exception exception)
        {
            string error = exception.Message;
            if (string.IsNullOrWhiteSpace(error))
            {
                error = exception.GetType().Name;
            }

            if (error.Length > 1024)
            {
                return error[..1024];
            }

            return error;
        }

        private void LogPublished(IReadOnlyList<OutboxDelivery> rows)
        {
            foreach (OutboxDelivery delivery in rows)
            {
                logger.LogInformation("Wysłano {MessageId} na {Topic}.", delivery.MessageId, delivery.Topic);
            }
        }
    }
}