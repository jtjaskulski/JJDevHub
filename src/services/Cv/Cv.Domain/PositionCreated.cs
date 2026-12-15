using JJDevHub.Shared.Kernel;

namespace Cv.Domain
{
    [EventName("cv.position-created.v1")]
    public sealed record PositionCreated(LocalizedText Text, DateTimeOffset OccurredAt, bool Hidden = false) : IDomainEvent;
}