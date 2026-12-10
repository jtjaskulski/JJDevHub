using Confluent.Kafka;

namespace Learning.Infrastructure.Messaging
{
    public interface IDeadLetter
    {
        Task PublishAsync(ConsumeResult<string, string> result, string error, CancellationToken cancellationToken);
    }
}