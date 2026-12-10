using Confluent.Kafka;

namespace Identity.Infrastructure.Messaging
{
    public static class KafkaProducerFactory
    {
        public const int MessageTimeoutMs = 10_000;

        public static IProducer<string, string> Create(string bootstrapServers)
        {
            if (string.IsNullOrWhiteSpace(bootstrapServers))
            {
                throw new InvalidOperationException("Brak Kafka:BootstrapServers.");
            }

            var config = new ProducerConfig
            {
                BootstrapServers = bootstrapServers,
                ClientId = KafkaHeaderExtensions.ProducerName,
                Acks = Acks.All,
                EnableIdempotence = true,
                LingerMs = 5,
                AllowAutoCreateTopics = false,
                MessageTimeoutMs = MessageTimeoutMs,
            };
            return new ProducerBuilder<string, string>(config).Build();
        }
    }
}
