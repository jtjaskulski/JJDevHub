using Confluent.Kafka;

namespace Contact.Infrastructure.Messaging
{
    public static class KafkaProducerFactory
    {
        public static IProducer<string, string> Create(string bootstrapServers)
        {
            if (string.IsNullOrWhiteSpace(bootstrapServers))
            {
                throw new InvalidOperationException("Brak Kafka:BootstrapServers.");
            }

            var config = new ProducerConfig
            {
                BootstrapServers = bootstrapServers,
                ClientId = KafkaInquiryProducer.ProducerName,
                Acks = Acks.All,
                EnableIdempotence = true,
                LingerMs = 5,
                AllowAutoCreateTopics = false,
                MessageTimeoutMs = 10_000,
            };
            return new ProducerBuilder<string, string>(config).Build();
        }
    }
}