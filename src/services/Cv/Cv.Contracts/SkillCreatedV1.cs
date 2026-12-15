using JJDevHub.Shared.Kernel;

namespace Cv.Contracts
{
    [EventName("cv.skill-created.v1")]
    public sealed record SkillCreatedV1(string TechnologySlug, string Level, DateTimeOffset OccurredAt, bool Hidden = false);
}