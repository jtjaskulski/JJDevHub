using Confluent.Kafka;

using Cv.Infrastructure.Read;

namespace Cv.Projector
{
    public static class CvConsumerConfig
    {
        public static ConsumerConfig Create(string bootstrapServers)
        {
            return Create(bootstrapServers, CvReadSchema.ConsumerName);
        }

        public static ConsumerConfig Create(string bootstrapServers, string groupId)
        {
            if (string.IsNullOrWhiteSpace(bootstrapServers))
            {
                throw new InvalidOperationException("Brak Kafka:BootstrapServers.");
            }

            if (string.IsNullOrWhiteSpace(groupId))
            {
                throw new InvalidOperationException("Brak grupy konsumenta.");
            }

            return new ConsumerConfig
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
        }
    }
}