using System.Diagnostics;

using Learning.Application.Ports;
using Learning.Infrastructure.Messaging;
using Learning.Infrastructure.Telemetry;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Learning.Relay
{
    public sealed partial class OutboxPublisher(
        IOutboxReader reader,
        IOutboxProducer producer,
        PublishResilience resilience,
        TimeProvider clock,
        ILogger<OutboxPublisher> logger,
        TimeSpan pollInterval) : BackgroundService
    {
        public static TimeSpan Retention => TimeSpan.FromDays(7);

        public async Task<int> PublishOnceAsync(CancellationToken cancellationToken)
        {
            if (resilience.BlocksBatch)
            {
                return 0;
            }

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
                    using Activity? activity = StartProducer(delivery);
                    await resilience.ExecuteAsync(
                        token => new ValueTask(producer.ProduceAsync(delivery, token)),
                        cancellationToken);
                }

                DateTimeOffset publishedAt = clock.GetUtcNow();
                await batch.MarkPublishedAsync(publishedAt, cancellationToken);
                RecordOutboxPublished(batch.Rows.Count);
                LogPublished(batch.Rows);
                return batch.Rows.Count;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                await batch.RecordFailureAsync(ErrorText(exception), cancellationToken);
                LogBatchFailed(logger, exception);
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
                    LogLoopFailed(logger, exception);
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

        private static Activity? StartProducer(OutboxDelivery delivery)
        {
            ActivityContext parent = KafkaTracePropagation.ExtractStored(delivery.TraceParent);
            Activity? activity = parent.TraceId == default
                ? LearningTelemetry.Source.StartActivity(LearningTelemetry.ProducerSpanName, ActivityKind.Producer)
                : LearningTelemetry.Source.StartActivity(LearningTelemetry.ProducerSpanName, ActivityKind.Producer, parent);
            if (activity is null)
            {
                return null;
            }

            LearningTelemetry.SetMessagingTags(activity, delivery.Topic, delivery.MessageId.ToString("D"));
            return activity;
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

        private void RecordOutboxPublished(int count)
        {
            try
            {
                LearningTelemetry.OutboxPublished.Add(count);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogMetricFailed(logger, exception);
            }
        }

        private void LogPublished(IReadOnlyList<OutboxDelivery> rows)
        {
            foreach (OutboxDelivery delivery in rows)
            {
                LogSent(logger, delivery.MessageId, delivery.Topic);
            }
        }

        [LoggerMessage(Level = LogLevel.Information, Message = "Wysłano {MessageId} na {Topic}.")]
        private static partial void LogSent(ILogger logger, Guid messageId, string topic);

        [LoggerMessage(Level = LogLevel.Warning, Message = "Nie wysłano partii outboxa.")]
        private static partial void LogBatchFailed(ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Error, Message = "Pętla relayu nie skończyła obiegu.")]
        private static partial void LogLoopFailed(ILogger logger, Exception exception);

        [LoggerMessage(Level = LogLevel.Warning, Message = "Licznik outboxa nie przyjął pomiaru.")]
        private static partial void LogMetricFailed(ILogger logger, Exception exception);
    }
}