using Identity.Application.Ports;

using Microsoft.Extensions.Logging;

namespace Identity.Infrastructure.Messaging
{
    public sealed class IdentityOutboxPublisher(
        IOutboxReader reader,
        IOutboxProducer producer,
        TimeProvider clock,
        ILogger<IdentityOutboxPublisher> logger)
    {
        public static readonly TimeSpan Retention = TimeSpan.FromDays(7);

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

                await batch.MarkPublishedAsync(clock.GetUtcNow(), cancellationToken);
                logger.LogInformation("Wysłano {Count} wiadomości rejestracji.", batch.Rows.Count);
                return batch.Rows.Count;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                await batch.RecordFailureAsync(ErrorText(exception), cancellationToken);
                logger.LogError(exception, "Wysyłka outboxa rejestracji nie doszła.");
                return 0;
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
    }
}
