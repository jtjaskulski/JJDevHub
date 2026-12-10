using System.Diagnostics;
using System.Diagnostics.Metrics;

using Confluent.Kafka;

using Learning.Contracts;
using Learning.Infrastructure.Messaging;
using Learning.Infrastructure.Read;
using Learning.Infrastructure.Telemetry;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Learning.Projector
{
    public sealed partial class CatalogConsumer(
        ICatalogProjection projection,
        IDeadLetter deadLetter,
        IConsumer<string, string> consumer,
        ILogger<CatalogConsumer> logger,
        TimeProvider clock,
        int maxAttempts) : BackgroundService
    {
        private static readonly TimeSpan DeadLetterRetryDelay = TimeSpan.FromMilliseconds(200);

        private readonly int _maxAttempts = Positive(maxAttempts);

        public async Task<CatalogHandled> HandleOnceAsync(ConsumeResult<string, string> result, CancellationToken cancellationToken)
        {
            using Activity? consume = StartConsume(result);
            if (!CatalogRows.TryRead(result.Message.Headers, result.Message.Value, out Guid messageId, out CatalogRow? row, out string reason) || row is null)
            {
                return await DeadLetterAsync(result, reason, cancellationToken);
            }

            return await ApplyAsync(result, messageId, row, cancellationToken);
        }

        public async Task<CatalogHandled> HandleAsync(ConsumeResult<string, string> result, CancellationToken cancellationToken)
        {
            using Activity? consume = StartConsume(result);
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
                    LogAttemptFailed(logger, exception, Id(result), attempts);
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
            RecordProjection(row, registered);
            if (registered)
            {
                LogStored(logger, row.Slug);
                return new CatalogHandled(true, false);
            }

            LogDuplicate(logger, row.Slug);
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
                    LogDeadLetterFailed(logger, exception, Id(result), attempt);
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

        private static Activity? StartConsume(ConsumeResult<string, string> result)
        {
            ActivityContext parent = KafkaTracePropagation.Extract(KafkaHeaderExtensions.ReadAll(result.Message?.Headers));
            string? topic = result.Topic;
            Activity? activity = parent.TraceId == default
                ? LearningTelemetry.Source.StartActivity(LearningTelemetry.ConsumerSpanName, ActivityKind.Consumer)
                : LearningTelemetry.Source.StartActivity(LearningTelemetry.ConsumerSpanName, ActivityKind.Consumer, parent);
            if (activity is null)
            {
                return null;
            }

            LearningTelemetry.SetMessagingTags(
                activity,
                topic,
                KafkaHeaderExtensions.Read(result.Message?.Headers, MessageHeaders.MessageId));
            return activity;
        }

        private void RecordProjection(CatalogRow row, bool registered)
        {
            try
            {
                if (row.Kind == CatalogKinds.Lesson)
                {
                    var tags = new TagList
                    {
                        { LearningTelemetry.KindTag, row.Kind },
                        { LearningTelemetry.ResultTag, registered ? LearningTelemetry.ResultStored : LearningTelemetry.ResultDuplicate },
                    };
                    LearningTelemetry.LessonsPublished.Add(1, tags);
                }

                if (!registered)
                {
                    return;
                }

                double lag = (clock.GetUtcNow() - row.UpdatedAt).TotalSeconds;
                if (lag < 0)
                {
                    lag = 0;
                }

                LearningTelemetry.ProjectionLag.Record(lag, new TagList { { LearningTelemetry.KindTag, row.Kind } });
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogMetricFailed(logger, exception);
            }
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

        [LoggerMessage(Level = LogLevel.Information, Message = "Zapisano {Slug}.")]
        private static partial void LogStored(ILogger logger, string slug);

        [LoggerMessage(Level = LogLevel.Information, Message = "Duplikat {Slug}.")]
        private static partial void LogDuplicate(ILogger logger, string slug);

        [LoggerMessage(Level = LogLevel.Warning, Message = "Zapis {MessageId} nie wszedł, próba {Attempt}.")]
        private static partial void LogAttemptFailed(ILogger logger, Exception exception, string messageId, int attempt);

        [LoggerMessage(Level = LogLevel.Warning, Message = "DLQ nie przyjął {MessageId}, próba {Attempt}.")]
        private static partial void LogDeadLetterFailed(ILogger logger, Exception exception, string messageId, int attempt);

        [LoggerMessage(Level = LogLevel.Warning, Message = "Metryka projekcji nie przyjęła pomiaru.")]
        private static partial void LogMetricFailed(ILogger logger, Exception exception);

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