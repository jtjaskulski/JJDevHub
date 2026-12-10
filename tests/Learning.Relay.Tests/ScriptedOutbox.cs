using Learning.Application.Ports;

namespace Learning.Relay.Tests
{
    internal sealed class ScriptedOutbox : IOutboxReader
    {
        public List<DateTimeOffset> Cutoffs { get; } = [];

        public List<DateTimeOffset> PublishedAt { get; } = [];

        public List<string> Errors { get; } = [];

        public Queue<IReadOnlyList<OutboxDelivery>> Batches { get; } = new();

        public Task DeletePublishedBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Cutoffs.Add(cutoff);
            return Task.CompletedTask;
        }

        public Task<IOutboxBatch> LockUnpublishedAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            IReadOnlyList<OutboxDelivery> rows = Batches.Count == 0
                ? []
                : Batches.Dequeue();
            return Task.FromResult<IOutboxBatch>(new Batch(rows, this));
        }

        private sealed class Batch(IReadOnlyList<OutboxDelivery> rows, ScriptedOutbox owner) : IOutboxBatch
        {
            public IReadOnlyList<OutboxDelivery> Rows { get; } = rows;

            public Task MarkPublishedAsync(DateTimeOffset publishedAt, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                owner.PublishedAt.Add(publishedAt);
                return Task.CompletedTask;
            }

            public Task RecordFailureAsync(string error, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                owner.Errors.Add(error);
                return Task.CompletedTask;
            }

            public ValueTask DisposeAsync()
            {
                return ValueTask.CompletedTask;
            }
        }
    }
}