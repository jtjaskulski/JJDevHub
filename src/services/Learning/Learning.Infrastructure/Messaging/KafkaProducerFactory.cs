using Confluent.Kafka;

namespace Learning.Infrastructure.Messaging
{
    public static class KafkaProducerFactory
    {
        public const string Name = "learning-relay";

        public const int MessageTimeoutMs = 10_000;

        public static ProducerConfig CreateConfig(string bootstrapServers)
        {
            return CreateConfig(bootstrapServers, Name);
        }

        public static ProducerConfig CreateConfig(string bootstrapServers, string clientId)
        {
            if (string.IsNullOrWhiteSpace(clientId))
            {
                throw new InvalidOperationException("Brak client id.");
            }

            return new ProducerConfig
            {
                BootstrapServers = Required(bootstrapServers),
                ClientId = clientId,
                Acks = Acks.All,
                EnableIdempotence = true,
                LingerMs = 5,
                CompressionType = CompressionType.Zstd,
                AllowAutoCreateTopics = false,
                MessageTimeoutMs = MessageTimeoutMs,
            };
        }

        public static IProducer<string, string> Create(string bootstrapServers)
        {
            return Create(bootstrapServers, Name);
        }

        public static IProducer<string, string> Create(string bootstrapServers, string clientId)
        {
            return new ProducerBuilder<string, string>(CreateConfig(bootstrapServers, clientId)).Build();
        }

        private static string Required(string bootstrapServers)
        {
            if (string.IsNullOrWhiteSpace(bootstrapServers))
            {
                throw new InvalidOperationException("Brak Kafka:BootstrapServers.");
            }

            return bootstrapServers;
        }
    }
}