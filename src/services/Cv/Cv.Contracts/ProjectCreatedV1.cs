using JJDevHub.Shared.Kernel;

namespace Cv.Contracts
{
    [EventName("cv.project-created.v1")]
    public sealed record ProjectCreatedV1(
        string TextPl,
        string TextEn,
        string[] TechnologySlugs,
        DateTimeOffset OccurredAt,
        bool Hidden = false);
}