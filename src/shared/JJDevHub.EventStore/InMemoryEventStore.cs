using JJDevHub.Shared.Kernel;

namespace JJDevHub.EventStore
{
    public sealed class InMemoryEventStore : IEventStore
    {
        private readonly Lock _gate = new();
        private readonly Dictionary<string, List<StoredEvent>> _streams = [];
        private long _position;

        public Task<Result> Append(
            StreamKey streamId,
            int expectedVersion,
            IReadOnlyList<NewEvent> events,
            CancellationToken cancellationToken)
        {
            Result? rejected = StreamGuard.Reject(streamId, events);
            if (rejected is Result failure)
            {
                return Task.FromResult(failure);
            }

            cancellationToken.ThrowIfCancellationRequested();
            lock (_gate)
            {
                return Task.FromResult(AppendLocked(streamId, expectedVersion, events));
            }
        }

        public Task<Result<IReadOnlyList<StreamEvent>>> Read(
            StreamKey streamId,
            CancellationToken cancellationToken)
        {
            Result? rejected = StreamGuard.RejectKey(streamId);
            if (rejected is Result failure)
            {
                return Task.FromResult(Result<IReadOnlyList<StreamEvent>>.Fail(failure.Error));
            }

            cancellationToken.ThrowIfCancellationRequested();
            lock (_gate)
            {
                return Task.FromResult(ReadLocked(streamId.Value));
            }
        }

        public Task<Result<IReadOnlyList<StoredEvent>>> ReadAfter(
            long position,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lock (_gate)
            {
                return Task.FromResult(ReadAfterLocked(position));
            }
        }

        private Result AppendLocked(StreamKey streamId, int expectedVersion, IReadOnlyList<NewEvent> events)
        {
            int current = CurrentVersion(streamId.Value);
            if (current != expectedVersion)
            {
                return StreamGuard.VersionConflict();
            }

            if (!_streams.TryGetValue(streamId.Value, out List<StoredEvent>? existing))
            {
                existing = [];
            }

            var appended = new List<StoredEvent>(existing.Count + events.Count);
            appended.AddRange(existing);
            for (int index = 0; index < events.Count; index++)
            {
                NewEvent item = events[index];
                _position++;
                appended.Add(new StoredEvent(
                    streamId.Value,
                    item.Type,
                    StreamGuard.VersionFor(expectedVersion, index),
                    _position,
                    item.Payload,
                    item.OccurredAt));
            }

            _streams[streamId.Value] = appended;
            return Result.Ok();
        }

        private Result<IReadOnlyList<StreamEvent>> ReadLocked(string streamId)
        {
            if (!_streams.TryGetValue(streamId, out List<StoredEvent>? existing))
            {
                return Result<IReadOnlyList<StreamEvent>>.Ok([]);
            }

            var events = new List<StreamEvent>(existing.Count);
            foreach (StoredEvent stored in existing)
            {
                events.Add(new StreamEvent(stored.Type, stored.Version, stored.Payload, stored.OccurredAt));
            }

            return Result<IReadOnlyList<StreamEvent>>.Ok(events);
        }

        private Result<IReadOnlyList<StoredEvent>> ReadAfterLocked(long position)
        {
            var events = new List<StoredEvent>();
            foreach (List<StoredEvent> stream in _streams.Values)
            {
                foreach (StoredEvent stored in stream)
                {
                    if (stored.Position <= position)
                    {
                        continue;
                    }

                    events.Add(stored);
                }
            }

            events.Sort(static (left, right) => left.Position.CompareTo(right.Position));
            return Result<IReadOnlyList<StoredEvent>>.Ok(events);
        }

        private int CurrentVersion(string streamId)
        {
            if (!_streams.TryGetValue(streamId, out List<StoredEvent>? existing) || existing.Count == 0)
            {
                return 0;
            }

            return existing[^1].Version;
        }
    }
}