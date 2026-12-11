using Confluent.Kafka;

using Cv.Infrastructure.Read;

namespace Cv.Projector
{
    public static class CvConsumerConfig
    {
        public static ConsumerConfig Create(string bootstrapServers)
        {
            if (string.IsNullOrWhiteSpace(bootstrapServers))
            {
                throw new InvalidOperationException("Brak Kafka:BootstrapServers.");
            }

            return new ConsumerConfig
            {
                BootstrapServers = bootstrapServers,
                GroupId = CvReadSchema.ConsumerName,
                ClientId = CvReadSchema.ConsumerName,
                EnableAutoCommit = false,
                EnableAutoOffsetStore = false,
                AutoOffsetReset = AutoOffsetReset.Earliest,
                PartitionAssignmentStrategy = PartitionAssignmentStrategy.CooperativeSticky,
                AllowAutoCreateTopics = false,
            };
        }
    }
}