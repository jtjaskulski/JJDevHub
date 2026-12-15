using Contact.Application;
using Contact.Application.Ports;

namespace Contact.Infrastructure.Memory
{
    public sealed class MemoryIdempotencyStore : IIdempotencyStore
    {
        private readonly Dictionary<string, IdempotencyEntry> _rows = [];

        private readonly SemaphoreSlim _gate = new(1, 1);

        public async Task<IIdempotencyLock> AcquireAsync(string scope, string key, CancellationToken cancellationToken)
        {
            await _gate.WaitAsync(cancellationToken);
            _rows.TryGetValue(scope + "\n" + key, out IdempotencyEntry? existing);
            return new Lease(this, scope, key, existing);
        }

        private void Release(string scope, string key, IdempotencyEntry? saved)
        {
            if (saved is not null)
            {
                _rows[scope + "\n" + key] = saved;
            }

            _gate.Release();
        }

        private sealed class Lease(MemoryIdempotencyStore store, string scope, string key, IdempotencyEntry? existing) : IIdempotencyLock
        {
            private IdempotencyEntry? _saved;

            private bool _released;

            public IdempotencyEntry? Existing { get; } = existing;

            public Task SaveAsync(IdempotencyEntry entry, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                _saved = entry;
                return Task.CompletedTask;
            }

            public Task CompleteAsync(CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return Task.CompletedTask;
            }

            public ValueTask DisposeAsync()
            {
                if (!_released)
                {
                    store.Release(scope, key, _saved);
                    _released = true;
                }

                return ValueTask.CompletedTask;
            }
        }
    }
}