namespace Cv.Application.Ports
{
    public interface IOutboxReader
    {
        Task<IOutboxBatch> LockUnpublishedAsync(CancellationToken cancellationToken);
    }
}