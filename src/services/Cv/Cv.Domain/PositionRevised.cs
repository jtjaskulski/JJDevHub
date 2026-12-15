using JJDevHub.Shared.Kernel;

namespace Cv.Domain
{
    [EventName("cv.position-revised.v1")]
    public sealed record PositionRevised(LocalizedText Text, DateTimeOffset OccurredAt, bool Hidden = false) : IDomainEvent;
}