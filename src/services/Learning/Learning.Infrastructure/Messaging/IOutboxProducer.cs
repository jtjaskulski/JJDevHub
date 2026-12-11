using Learning.Application.Ports;

namespace Learning.Infrastructure.Messaging
{
    public interface IOutboxProducer
    {
        Task ProduceAsync(OutboxDelivery delivery, CancellationToken cancellationToken);
    }
}