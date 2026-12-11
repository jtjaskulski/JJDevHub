using Learning.Application.Ports;

namespace Learning.Relay.Tests
{
    internal sealed class ScriptedOutbox : IOutboxReader
    {
        public Queue<IReadOnlyList<OutboxDelivery>> Batches { get; } = new();

        public List<DateTimeOffset> PublishedAt { get; } = [];

        public List<DateTimeOffset> Cutoffs { get; } = [];

        public List<string> Errors { get; } = [];

        public int LockCalls { get; private set; }

        public int DeleteCalls { get; private set; }

        public Task DeletePublishedBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            DeleteCalls++;
            Cutoffs.Add(cutoff);
            return Task.CompletedTask;
        }

        public Task<IOutboxBatch> LockUnpublishedAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            LockCalls++;
            IReadOnlyList<OutboxDelivery> rows = Batches.Count == 0 ? [] : Batches.Dequeue();
            return Task.FromResult<IOutboxBatch>(new ScriptedBatch(rows, PublishedAt, Errors));
        }

        private sealed class ScriptedBatch(
            IReadOnlyList<OutboxDelivery> rows,
            List<DateTimeOffset> publishedAt,
            List<string> errors) : IOutboxBatch
        {
            public IReadOnlyList<OutboxDelivery> Rows { get; } = rows;

            public Task MarkPublishedAsync(DateTimeOffset publishedAtValue, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                publishedAt.Add(publishedAtValue);
                return Task.CompletedTask;
            }

            public Task RecordFailureAsync(string error, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                errors.Add(error);
                return Task.CompletedTask;
            }

            public ValueTask DisposeAsync()
            {
                return ValueTask.CompletedTask;
            }
        }
    }
}