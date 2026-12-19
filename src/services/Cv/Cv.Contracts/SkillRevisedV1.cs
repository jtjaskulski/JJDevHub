using JJDevHub.Shared.Kernel;

namespace Cv.Contracts
{
    [EventName("cv.skill-revised.v1")]
    public sealed record SkillRevisedV1(string Level, DateTimeOffset OccurredAt, bool Hidden = false);
}