using Learning.Application;
using Learning.Application.Ports;

namespace Learning.Api.Tests
{
    public sealed class MemoryIdempotencyStore : IIdempotencyStore
    {
        public Task<IIdempotencyLock> AcquireAsync(string scope, string key, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<IIdempotencyLock>(new Lock());
        }

        private sealed class Lock : IIdempotencyLock
        {
            public IdempotencyEntry? Existing => null;

            public Task SaveAsync(IdempotencyEntry entry, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return Task.CompletedTask;
            }

            public Task CompleteAsync(CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return Task.CompletedTask;
            }

            public ValueTask DisposeAsync()
            {
                return ValueTask.CompletedTask;
            }
        }
    }
}
