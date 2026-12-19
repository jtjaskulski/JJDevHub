using JJDevHub.Shared.Kernel;

namespace Cv.Contracts
{
    [EventName("cv.skill-removed.v1")]
    public sealed record SkillRemovedV1(DateTimeOffset OccurredAt);
}