using Confluent.Kafka;

using Microsoft.Extensions.Logging;

using News.Contracts;
using News.Infrastructure.Read;

namespace News.Projector
{
    public sealed class ArticleConsumer(
        IConsumer<string, string> consumer,
        IProducer<string, string> deadLetter,
        string readConnection,
        ILogger<ArticleConsumer> logger) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                ConsumeResult<string, string> record = consumer.Consume(stoppingToken);
                await HandleAsync(record, stoppingToken);
            }
        }

        private async Task HandleAsync(ConsumeResult<string, string> record, CancellationToken cancellationToken)
        {
            Message<string, string>? kafkaMessage = record.Message;
            if (kafkaMessage is null)
            {
                return;
            }

            if (!ArticleMessages.TryRead(record, out ArticleMessage? message) || message is null)
            {
                await deadLetter.ProduceAsync(
                    KafkaTopics.ArticlesDlq,
                    new Message<string, string> { Key = kafkaMessage.Key, Value = kafkaMessage.Value },
                    cancellationToken);
                consumer.Commit(record);
                return;
            }

            bool saved = await ArticleDocumentStore.SaveAsync(
                readConnection,
                message.MessageId,
                message.Key,
                message.Type,
                message.Payload,
                message.StreamVersion,
                cancellationToken);
            if (!saved)
            {
                logger.LogWarning("news.projector.reject {Key}", message.Key);
                await deadLetter.ProduceAsync(
                    KafkaTopics.ArticlesDlq,
                    new Message<string, string> { Key = message.Key, Value = message.Payload },
                    cancellationToken);
            }

            consumer.Commit(record);
        }
    }
}