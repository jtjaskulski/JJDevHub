using JJDevHub.Shared.Kernel;

namespace Cv.Domain
{
    [EventName("cv.activity-created.v1")]
    public sealed record ActivityCreated(LocalizedText Text, DateTimeOffset OccurredAt, bool Hidden = false) : IDomainEvent;
}