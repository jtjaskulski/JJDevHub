using News.Application;

namespace News.Application.Ports
{
    public interface IIdempotencyStore
    {
        Task<IIdempotencyLock> AcquireAsync(string scope, string key, CancellationToken cancellationToken);
    }
}