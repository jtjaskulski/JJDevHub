namespace Cv.Application.Ports
{
    public interface IOutboxProducer
    {
        Task ProduceAsync(OutboxDelivery delivery, CancellationToken cancellationToken);
    }
}