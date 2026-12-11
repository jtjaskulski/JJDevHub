using Cv.Application;

namespace Cv.Application.Ports
{
    public interface IIdempotencyStore
    {
        Task<IIdempotencyLock> AcquireAsync(string scope, string key, CancellationToken cancellationToken);
    }
}