using Confluent.Kafka;

using Identity.Application.Ports;

namespace Identity.Infrastructure.Messaging
{
    public sealed class KafkaOutboxProducer(IProducer<string, string> producer) : IOutboxProducer
    {
        public async Task ProduceAsync(OutboxDelivery delivery, CancellationToken cancellationToken)
        {
            var message = new Message<string, string>
            {
                Key = delivery.Key,
                Value = delivery.Payload,
                Headers = KafkaHeaderExtensions.Create(delivery),
            };
            await producer.ProduceAsync(delivery.Topic, message, cancellationToken);
        }
    }
}
