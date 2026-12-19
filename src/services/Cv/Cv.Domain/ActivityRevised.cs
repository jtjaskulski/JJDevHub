using JJDevHub.Shared.Kernel;

namespace Cv.Domain
{
    [EventName("cv.activity-revised.v1")]
    public sealed record ActivityRevised(LocalizedText Text, DateTimeOffset OccurredAt, bool Hidden = false) : IDomainEvent;
}