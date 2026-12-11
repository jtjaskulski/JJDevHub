using JJDevHub.Shared.Kernel;

namespace Cv.Domain
{
    [EventName("cv.skill-removed.v1")]
    public sealed record SkillRemoved(DateTimeOffset OccurredAt) : IDomainEvent;
}