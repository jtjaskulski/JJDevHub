using Contact.Application.Ports;

namespace Contact.Infrastructure.Memory
{
    public sealed class MemoryPushDeliveries : IPushDeliveries
    {
        private readonly Lock _gate = new();

        private readonly Dictionary<Guid, PushDeliveryState> _rows = [];

        public Task<PushDeliveryState?> FindAsync(Guid messageId, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lock (_gate)
            {
                _rows.TryGetValue(messageId, out PushDeliveryState? state);
                return Task.FromResult(state);
            }
        }

        public Task<bool> TryClaimAsync(Guid messageId, string channel, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lock (_gate)
            {
                if (_rows.TryGetValue(messageId, out PushDeliveryState? existing))
                {
                    if (existing.SentAt is not null || existing.SkippedAt is not null)
                    {
                        return Task.FromResult(false);
                    }

                    _rows[messageId] = existing with { Attempts = existing.Attempts + 1 };
                    return Task.FromResult(true);
                }

                _rows[messageId] = new PushDeliveryState(messageId, channel, null, null, 1);
                return Task.FromResult(true);
            }
        }

        public Task MarkSentAsync(Guid messageId, DateTimeOffset sentAt, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lock (_gate)
            {
                if (!_rows.TryGetValue(messageId, out PushDeliveryState? state))
                {
                    throw new InvalidOperationException("Brak wiersza push_delivery.");
                }

                _rows[messageId] = state with { SentAt = sentAt };
            }

            return Task.CompletedTask;
        }

        public Task MarkSkippedAsync(Guid messageId, string channel, DateTimeOffset skippedAt, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lock (_gate)
            {
                if (_rows.TryGetValue(messageId, out PushDeliveryState? state))
                {
                    _rows[messageId] = state with { Channel = channel, SkippedAt = skippedAt };
                }
                else
                {
                    _rows[messageId] = new PushDeliveryState(messageId, channel, null, skippedAt, 0);
                }
            }

            return Task.CompletedTask;
        }
    }
}