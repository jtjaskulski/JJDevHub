using JJDevHub.Shared.Kernel;

namespace Cv.Domain
{
    [EventName("cv.skill-revised.v1")]
    public sealed record SkillRevised(Level Level, DateTimeOffset OccurredAt, bool Hidden = false) : IDomainEvent;
}