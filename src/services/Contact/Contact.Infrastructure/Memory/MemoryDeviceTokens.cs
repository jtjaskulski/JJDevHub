using Contact.Application.Ports;

namespace Contact.Infrastructure.Memory
{
    public sealed class MemoryDeviceTokens : IDeviceTokens
    {
        private readonly Lock _gate = new();

        private readonly Dictionary<string, OwnerDevice> _rows = [];

        public Task SaveAsync(
            string ownerSub,
            string token,
            string platform,
            DateTimeOffset registeredAt,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lock (_gate)
            {
                _rows[token] = new OwnerDevice(token, ownerSub, platform);
            }

            return Task.CompletedTask;
        }

        public Task RemoveAsync(string ownerSub, string token, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lock (_gate)
            {
                if (_rows.TryGetValue(token, out OwnerDevice? row) && row.OwnerSub == ownerSub)
                {
                    _rows.Remove(token);
                }
            }

            return Task.CompletedTask;
        }

        public Task<OwnerDevice?> FindAsync(string token, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lock (_gate)
            {
                _rows.TryGetValue(token, out OwnerDevice? row);
                return Task.FromResult(row);
            }
        }

        public Task<IReadOnlyList<string>> ListTokensAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lock (_gate)
            {
                string[] tokens = _rows.Keys.OrderBy(item => item, StringComparer.Ordinal).ToArray();
                return Task.FromResult<IReadOnlyList<string>>(tokens);
            }
        }
    }
}