namespace News.Application.Ports
{
    public interface IOutbox
    {
        Task EnqueueAsync(OutboxMessage message, CancellationToken cancellationToken);
    }
}