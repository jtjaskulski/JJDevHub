using Learning.Application;

namespace Learning.Application.Ports
{
    public interface IIdempotencyLock : IAsyncDisposable
    {
        IdempotencyEntry? Existing { get; }

        Task SaveAsync(IdempotencyEntry entry, CancellationToken cancellationToken);

        Task CompleteAsync(CancellationToken cancellationToken);
    }
}