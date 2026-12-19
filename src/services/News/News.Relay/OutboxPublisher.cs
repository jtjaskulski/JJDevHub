using Confluent.Kafka;

using Microsoft.Extensions.Logging;

using News.Application.Ports;

using Npgsql;

namespace News.Relay
{
    public sealed class OutboxPublisher(
        IOutboxReader reader,
        IOutboxProducer producer,
        TimeProvider clock,
        ILogger<OutboxPublisher> logger,
        TimeSpan poll) : BackgroundService
    {
        public async Task<int> PublishOnceAsync(CancellationToken cancellationToken)
        {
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
                return batch.Rows.Count;
            }
            catch (KafkaException exception)
            {
                await batch.RecordFailureAsync(exception.Message, cancellationToken);
                logger.LogError(exception, "news.relay.publish");
                return 0;
            }
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await PublishOnceAsync(stoppingToken);
                }
                catch (NpgsqlException exception)
                {
                    logger.LogError(exception, "news.relay.database");
                }

                await Task.Delay(poll, stoppingToken);
            }
        }
    }
}