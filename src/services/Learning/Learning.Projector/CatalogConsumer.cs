using Confluent.Kafka;

using Learning.Contracts;
using Learning.Infrastructure.Messaging;
using Learning.Infrastructure.Read;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Learning.Projector
{
    public sealed class CatalogConsumer(
        ICatalogProjection projection,
        IDeadLetter deadLetter,
        IConsumer<string, string> consumer,
        ILogger<CatalogConsumer> logger,
        int maxAttempts) : BackgroundService
    {
        private static readonly TimeSpan DeadLetterRetryDelay = TimeSpan.FromMilliseconds(200);

        private readonly int _maxAttempts = Positive(maxAttempts);

        public async Task<CatalogHandled> HandleOnceAsync(ConsumeResult<string, string> result, CancellationToken cancellationToken)
        {
            if (!CatalogRows.TryRead(result.Message.Headers, result.Message.Value, out Guid messageId, out CatalogRow? row, out string reason) || row is null)
            {
                return await DeadLetterAsync(result, reason, cancellationToken);
            }

            return await ApplyAsync(result, messageId, row, cancellationToken);
        }

        public async Task<CatalogHandled> HandleAsync(ConsumeResult<string, string> result, CancellationToken cancellationToken)
        {
            if (!CatalogRows.TryRead(result.Message.Headers, result.Message.Value, out Guid messageId, out CatalogRow? row, out string reason) || row is null)
            {
                return await DeadLetterAsync(result, reason, cancellationToken);
            }

            int attempts = 0;
            while (true)
            {
                try
                {
                    return await ApplyAsync(result, messageId, row, cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    attempts++;
                    logger.LogWarning(exception, "Zapis {MessageId} nie wszedł, próba {Attempt}.", Id(result), attempts);
                    if (attempts < _maxAttempts)
                    {
                        continue;
                    }

                    return await DeadLetterAsync(result, exception.Message, cancellationToken);
                }
            }
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            consumer.Subscribe(KafkaTopics.Catalog);
            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    ConsumeResult<string, string> result;
                    try
                    {
                        result = consumer.Consume(stoppingToken);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }

                    await HandleAsync(result, stoppingToken);
                }
            }
            finally
            {
                consumer.Close();
            }
        }

        private async Task<CatalogHandled> ApplyAsync(
            ConsumeResult<string, string> result,
            Guid messageId,
            CatalogRow row,
            CancellationToken cancellationToken)
        {
            bool registered = await projection.ApplyAsync(messageId, row, cancellationToken);
            Commit(result);
            if (registered)
            {
                logger.LogInformation("Zapisano {MessageId}.", messageId);
                return new CatalogHandled(true, false);
            }

            logger.LogInformation("Duplikat {MessageId}.", messageId);
            return new CatalogHandled(false, false);
        }

        private async Task<CatalogHandled> DeadLetterAsync(
            ConsumeResult<string, string> result,
            string reason,
            CancellationToken cancellationToken)
        {
            await PublishDeadLetterAsync(result, reason, cancellationToken);
            Commit(result);
            return new CatalogHandled(false, true);
        }

        private async Task PublishDeadLetterAsync(ConsumeResult<string, string> result, string error, CancellationToken cancellationToken)
        {
            Exception? failure = null;
            for (int attempt = 1; attempt <= _maxAttempts; attempt++)
            {
                try
                {
                    await deadLetter.PublishAsync(result, error, cancellationToken);
                    return;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    failure = exception;
                    logger.LogWarning(exception, "DLQ nie przyjął {MessageId}, próba {Attempt}.", Id(result), attempt);
                    if (attempt < _maxAttempts)
                    {
                        await Task.Delay(DeadLetterRetryDelay, cancellationToken);
                    }
                }
            }

            if (failure is null)
            {
                throw new InvalidOperationException("DLQ nie przyjął wiadomości.");
            }

            throw failure;
        }

        private void Commit(ConsumeResult<string, string> result)
        {
            consumer.StoreOffset(result);
            consumer.Commit();
        }

        private static string Id(ConsumeResult<string, string> result)
        {
            string? value = KafkaHeaderExtensions.Read(result.Message.Headers, MessageHeaders.MessageId);
            if (string.IsNullOrWhiteSpace(value))
            {
                return "brak";
            }

            return value;
        }

        private static int Positive(int value)
        {
            if (value < 1)
            {
                throw new InvalidOperationException("Zły Projector:MaxAttempts.");
            }

            return value;
        }
    }
}