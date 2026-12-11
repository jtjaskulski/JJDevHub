using Confluent.Kafka;

namespace Learning.Infrastructure.Messaging
{
    public static class KafkaConsumerFactory
    {
        public const string GroupId = "learning-projector";

        public static ConsumerConfig CreateConfig(string bootstrapServers)
        {
            return CreateConfig(bootstrapServers, GroupId);
        }

        public static ConsumerConfig CreateConfig(string bootstrapServers, string groupId)
        {
            if (string.IsNullOrWhiteSpace(groupId))
            {
                throw new InvalidOperationException("Brak grupy konsumenta.");
            }

            return new ConsumerConfig
            {
                BootstrapServers = Required(bootstrapServers),
                GroupId = groupId,
                ClientId = groupId,
                EnableAutoCommit = false,
                EnableAutoOffsetStore = false,
                AutoOffsetReset = AutoOffsetReset.Earliest,
                PartitionAssignmentStrategy = PartitionAssignmentStrategy.CooperativeSticky,
                AllowAutoCreateTopics = false,
            };
        }

        public static IConsumer<string, string> Create(string bootstrapServers)
        {
            return Create(bootstrapServers, GroupId);
        }

        public static IConsumer<string, string> Create(string bootstrapServers, string groupId)
        {
            return new ConsumerBuilder<string, string>(CreateConfig(bootstrapServers, groupId)).Build();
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