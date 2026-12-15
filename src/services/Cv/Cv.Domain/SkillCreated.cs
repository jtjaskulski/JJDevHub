using JJDevHub.Shared.Kernel;

namespace Cv.Domain
{
    [EventName("cv.skill-created.v1")]
    public sealed record SkillCreated(Slug TechnologySlug, Level Level, DateTimeOffset OccurredAt, bool Hidden = false) : IDomainEvent;
}