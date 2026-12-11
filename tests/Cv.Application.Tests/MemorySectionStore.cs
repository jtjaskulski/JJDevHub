using Cv.Application;
using Cv.Application.Ports;

using JJDevHub.Audit;
using JJDevHub.EventStore;
using JJDevHub.Shared.Kernel;

namespace Cv.Application.Tests
{
    public sealed class MemorySectionStore : IEventStore, ISectionIndex, IOutbox, IUnitOfWork, IAuditLog
    {
        private readonly InMemoryEventStore _events = new();
        private readonly Dictionary<Guid, SectionPointer> _rows = [];

        private SectionPointer? _profile;

        public List<string> Calls { get; } = [];

        public List<OutboxMessage> Messages { get; } = [];

        public int Reads { get; private set; }

        public Task<Result> Append(
            StreamKey streamId,
            int expectedVersion,
            IReadOnlyList<NewEvent> events,
            CancellationToken cancellationToken)
        {
            Calls.Add("Append");
            return _events.Append(streamId, expectedVersion, events, cancellationToken);
        }

        public Task<Result<IReadOnlyList<StreamEvent>>> Read(StreamKey streamId, CancellationToken cancellationToken)
        {
            Reads++;
            Calls.Add("Read");
            return _events.Read(streamId, cancellationToken);
        }

        public Task<Result<IReadOnlyList<StoredEvent>>> ReadAfter(long position, CancellationToken cancellationToken)
        {
            Calls.Add("ReadAfter");
            return _events.ReadAfter(position, cancellationToken);
        }

        public Task<SectionPointer?> FindAsync(Guid id, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _rows.TryGetValue(id, out SectionPointer? pointer);
            return Task.FromResult(pointer);
        }

        public Task<SectionPointer?> FindProfileAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(_profile);
        }

        public Task<Result> InsertAsync(SectionPointer pointer, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (pointer.Kind == SectionKinds.Profile && _profile is not null)
            {
                return Task.FromResult(Result.Fail(ResultErrorKind.Conflict, "cv.profile.exists"));
            }

            if (!_rows.TryAdd(pointer.Id, pointer))
            {
                return Task.FromResult(Result.Fail(ResultErrorKind.Conflict, "cv.section.conflict"));
            }

            if (pointer.Kind == SectionKinds.Profile)
            {
                _profile = pointer;
            }

            return Task.FromResult(Result.Ok());
        }

        public Task EnqueueAsync(OutboxMessage message, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Messages.Add(message);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.CompletedTask;
        }

        public Task AppendAsync(AuditDraft draft, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<AuditEntry>> ListAsync(CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Lista audytu nie jest w teście zapisu.");
        }

        public Task<AuditVerification> VerifyAsync(CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Weryfikacja audytu nie jest w teście zapisu.");
        }
    }
}