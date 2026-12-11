using JJDevHub.Audit;
using JJDevHub.EventStore;
using JJDevHub.Shared.Kernel;

using News.Application.Ports;

namespace News.Tests
{
    public sealed class MemoryArticleStore : IEventStore, IArticleIndex, IOutbox, IUnitOfWork, IAuditLog
    {
        private readonly Dictionary<string, List<StreamEvent>> _streams = [];
        private readonly Dictionary<string, ArticlePointer> _index = [];
        private readonly List<OutboxMessage> _outbox = [];
        private readonly List<AuditDraft> _audits = [];
        private readonly List<ArticlePointer> _pendingIndex = [];
        private readonly List<OutboxMessage> _pendingOutbox = [];
        private readonly List<AuditDraft> _pendingAudits = [];
        private readonly List<NewEvent> _pendingEvents = [];
        private string? _pendingStream;
        private int _pendingExpected;

        public bool FailCommit { get; set; }

        public int Reads { get; private set; }

        public IReadOnlyList<OutboxMessage> Messages => _outbox;

        public IReadOnlyList<AuditDraft> Audits => _audits;

        public int TotalEvents
        {
            get
            {
                int total = 0;
                foreach (List<StreamEvent> events in _streams.Values)
                {
                    total += events.Count;
                }

                return total;
            }
        }

        public int Count(string streamId)
        {
            if (!_streams.TryGetValue(streamId, out List<StreamEvent>? events))
            {
                return 0;
            }

            return events.Count;
        }

        public StreamEvent? Last(string streamId)
        {
            if (!_streams.TryGetValue(streamId, out List<StreamEvent>? events) || events.Count == 0)
            {
                return null;
            }

            return events[^1];
        }

        public Task<Result> Append(
            StreamKey streamId,
            int expectedVersion,
            IReadOnlyList<NewEvent> events,
            CancellationToken cancellationToken)
        {
            if (Current(streamId.Value) != expectedVersion)
            {
                return Task.FromResult(Result.Fail(ResultErrorKind.Conflict, "stream.version.conflict"));
            }

            _pendingStream = streamId.Value;
            _pendingExpected = expectedVersion;
            _pendingEvents.AddRange(events);
            return Task.FromResult(Result.Ok());
        }

        public Task<Result<IReadOnlyList<StreamEvent>>> Read(StreamKey streamId, CancellationToken cancellationToken)
        {
            Reads++;
            if (!_streams.TryGetValue(streamId.Value, out List<StreamEvent>? events))
            {
                return Task.FromResult(Result<IReadOnlyList<StreamEvent>>.Ok((IReadOnlyList<StreamEvent>)[]));
            }

            return Task.FromResult(Result<IReadOnlyList<StreamEvent>>.Ok(events.ToArray()));
        }

        public Task<Result<IReadOnlyList<StoredEvent>>> ReadAfter(long position, CancellationToken cancellationToken)
        {
            return Task.FromResult(Result<IReadOnlyList<StoredEvent>>.Ok((IReadOnlyList<StoredEvent>)[]));
        }

        public Task<ArticlePointer?> FindAsync(string slug, CancellationToken cancellationToken)
        {
            if (_index.TryGetValue(slug, out ArticlePointer? pointer))
            {
                return Task.FromResult<ArticlePointer?>(pointer);
            }

            return Task.FromResult<ArticlePointer?>(null);
        }

        public Task<Result> InsertAsync(ArticlePointer pointer, CancellationToken cancellationToken)
        {
            if (_index.ContainsKey(pointer.Slug) || _pendingIndex.Exists(item => item.Slug == pointer.Slug))
            {
                return Task.FromResult(Result.Fail(ResultErrorKind.Conflict, "news.slug.taken"));
            }

            _pendingIndex.Add(pointer);
            return Task.FromResult(Result.Ok());
        }

        public Task EnqueueAsync(OutboxMessage message, CancellationToken cancellationToken)
        {
            _pendingOutbox.Add(message);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            if (FailCommit)
            {
                Clear();
                throw new InvalidOperationException("news.commit.failed");
            }

            if (_pendingStream is not null)
            {
                if (!_streams.TryGetValue(_pendingStream, out List<StreamEvent>? events))
                {
                    events = [];
                    _streams[_pendingStream] = events;
                }

                for (int index = 0; index < _pendingEvents.Count; index++)
                {
                    NewEvent item = _pendingEvents[index];
                    events.Add(new StreamEvent(item.Type, _pendingExpected + index + 1, item.Payload, item.OccurredAt));
                }
            }

            foreach (ArticlePointer pointer in _pendingIndex)
            {
                _index[pointer.Slug] = pointer;
            }

            _outbox.AddRange(_pendingOutbox);
            _audits.AddRange(_pendingAudits);
            Clear();
            return Task.CompletedTask;
        }

        public Task AppendAsync(AuditDraft draft, CancellationToken cancellationToken)
        {
            _pendingAudits.Add(draft);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<AuditEntry>> ListAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<AuditEntry>>([]);
        }

        public Task<AuditVerification> VerifyAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(new AuditVerification(true, 0, null));
        }

        private int Current(string streamId)
        {
            if (!_streams.TryGetValue(streamId, out List<StreamEvent>? events) || events.Count == 0)
            {
                return 0;
            }

            return events[^1].Version;
        }

        private void Clear()
        {
            _pendingIndex.Clear();
            _pendingOutbox.Clear();
            _pendingAudits.Clear();
            _pendingEvents.Clear();
            _pendingStream = null;
        }
    }
}