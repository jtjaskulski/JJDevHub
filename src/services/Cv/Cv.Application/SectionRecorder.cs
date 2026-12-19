using System.Text;

using Cv.Application.Ports;
using Cv.Contracts;
using Cv.Domain;

using JJDevHub.Audit;
using JJDevHub.EventStore;
using JJDevHub.Shared.Kernel;

namespace Cv.Application
{
    public sealed class SectionRecorder(
        ISectionIndex index,
        IEventStore store,
        IOutbox outbox,
        IUnitOfWork unitOfWork,
        IAuditLog audit,
        ICorrelationId correlationId)
    {
        public Task<SectionPointer?> FindProfileAsync(CancellationToken cancellationToken)
        {
            return index.FindProfileAsync(cancellationToken);
        }

        public Task<Result> InsertAsync(SectionPointer pointer, CancellationToken cancellationToken)
        {
            return index.InsertAsync(pointer, cancellationToken);
        }

        public async Task<Result<AggregateRoot>> LoadAsync(string kind, Guid id, CancellationToken cancellationToken)
        {
            SectionPointer? pointer = await index.FindAsync(id, cancellationToken);
            if (pointer is null || pointer.Kind != kind)
            {
                return Result<AggregateRoot>.Fail(ResultErrorKind.NotFound, "cv.section.missing");
            }

            Result<StreamKey> key = StreamKey.Create(pointer.StreamId);
            if (!key.IsSuccess)
            {
                return Result<AggregateRoot>.Fail(key.Error);
            }

            Result<IReadOnlyList<StreamEvent>> history = await store.Read(key.Value, cancellationToken);
            if (!history.IsSuccess)
            {
                return Result<AggregateRoot>.Fail(history.Error);
            }

            AggregateRoot section = Blank(kind, pointer.Id);
            Result replayed = SectionEvents.Replay(section, history.Value);
            if (!replayed.IsSuccess)
            {
                return Result<AggregateRoot>.Fail(replayed.Error);
            }

            return Result<AggregateRoot>.Ok(section);
        }

        public async Task<Result<int>> CommitAsync(
            AggregateRoot section,
            string kind,
            string actor,
            string action,
            string? before,
            CancellationToken cancellationToken)
        {
            if (section.UncommittedEvents.Count == 0)
            {
                return Result<int>.Ok(section.Version);
            }

            int expected = section.Version - section.UncommittedEvents.Count;
            var events = new List<NewEvent>(section.UncommittedEvents.Count);
            foreach (IDomainEvent domainEvent in section.UncommittedEvents)
            {
                events.Add(SectionEvents.ToStored(domainEvent));
            }

            Result<StreamKey> key = StreamKey.Create(SectionKinds.Stream(kind, section.Id));
            if (!key.IsSuccess)
            {
                return Result<int>.Fail(key.Error);
            }

            Result appended = await store.Append(key.Value, expected, events, cancellationToken);
            if (!appended.IsSuccess)
            {
                return Result<int>.Fail(appended.Error);
            }

            await EnqueueAsync(section.Id, events, expected, cancellationToken);
            NewEvent last = events[^1];
            await audit.AppendAsync(
                new AuditDraft(
                    last.OccurredAt,
                    actor,
                    action,
                    kind,
                    section.Id,
                    before,
                    SectionDocuments.Describe(section),
                    correlationId.Current),
                cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<int>.Ok(section.Version);
        }

        private static AggregateRoot Blank(string kind, Guid id)
        {
            switch (kind)
            {
                case SectionKinds.Profile:
                    return Profile.Blank(id);
                case SectionKinds.Position:
                    return Position.Blank(id);
                case SectionKinds.Project:
                    return Project.Blank(id);
                case SectionKinds.Education:
                    return Education.Blank(id);
                case SectionKinds.Activity:
                    return Activity.Blank(id);
                case SectionKinds.Language:
                    return Language.Blank(id);
                case SectionKinds.Skill:
                    return Skill.Blank(id);
                default:
                    throw new InvalidOperationException($"Section kind {kind} is unknown.");
            }
        }

        private async Task EnqueueAsync(
            Guid id,
            IReadOnlyList<NewEvent> events,
            int expected,
            CancellationToken cancellationToken)
        {
            string key = id.ToString("D");
            for (int index = 0; index < events.Count; index++)
            {
                NewEvent item = events[index];
                await outbox.EnqueueAsync(
                    new OutboxMessage(
                        Guid.CreateVersion7(),
                        KafkaTopics.Sections,
                        key,
                        item.Type,
                        SectionEvents.SchemaVersion(item.Type),
                        Encoding.UTF8.GetString(item.Payload.Span),
                        correlationId.Current,
                        expected + index + 1,
                        item.OccurredAt),
                    cancellationToken);
            }
        }
    }
}