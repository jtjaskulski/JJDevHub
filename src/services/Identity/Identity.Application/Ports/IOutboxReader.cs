namespace Identity.Application.Ports
{
    public interface IOutboxReader
    {
        Task DeletePublishedBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken);

        Task<IOutboxBatch> LockUnpublishedAsync(CancellationToken cancellationToken);
    }
}
