using Confluent.Kafka;

namespace Identity.Infrastructure.Messaging
{
    public static class KafkaConsumerFactory
    {
        public static IConsumer<string, string> Create(string bootstrapServers, string groupId)
        {
            if (string.IsNullOrWhiteSpace(bootstrapServers))
            {
                throw new InvalidOperationException("Brak Kafka:BootstrapServers.");
            }

            if (string.IsNullOrWhiteSpace(groupId))
            {
                throw new InvalidOperationException("Brak grupy konsumenta.");
            }

            var config = new ConsumerConfig
            {
                BootstrapServers = bootstrapServers,
                GroupId = groupId,
                ClientId = groupId,
                EnableAutoCommit = false,
                EnableAutoOffsetStore = false,
                AutoOffsetReset = AutoOffsetReset.Earliest,
                PartitionAssignmentStrategy = PartitionAssignmentStrategy.CooperativeSticky,
                AllowAutoCreateTopics = false,
            };
            return new ConsumerBuilder<string, string>(config).Build();
        }
    }
}
