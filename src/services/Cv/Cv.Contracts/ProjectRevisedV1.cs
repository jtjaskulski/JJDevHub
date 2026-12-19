using JJDevHub.Shared.Kernel;

namespace Cv.Contracts
{
    [EventName("cv.project-revised.v1")]
    public sealed record ProjectRevisedV1(
        string TextPl,
        string TextEn,
        string[] TechnologySlugs,
        DateTimeOffset OccurredAt,
        bool Hidden = false);
}