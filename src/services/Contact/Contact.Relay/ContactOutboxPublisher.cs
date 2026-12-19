using Contact.Application.Ports;

using Microsoft.Extensions.Logging;

namespace Contact.Relay
{
    public sealed class ContactOutboxPublisher(
        IOutboxReader reader,
        IOutboxProducer producer,
        TimeProvider clock,
        ILogger<ContactOutboxPublisher> logger)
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
                logger.LogInformation("Wysłano {Count} zapytań kontaktu.", batch.Rows.Count);
                return batch.Rows.Count;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                await batch.RecordFailureAsync(Trim(exception.Message), cancellationToken);
                logger.LogError(exception, "Wysyłka outboxa kontaktu nie doszła.");
                return 0;
            }
        }

        private static string Trim(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return "error";
            }

            if (message.Length > 1024)
            {
                return message[..1024];
            }

            return message;
        }
    }
}