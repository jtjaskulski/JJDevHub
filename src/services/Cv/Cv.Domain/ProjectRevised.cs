using JJDevHub.Shared.Kernel;

namespace Cv.Domain
{
    [EventName("cv.project-revised.v1")]
    public sealed record ProjectRevised(
        LocalizedText Text,
        IReadOnlyList<Slug> TechnologySlugs,
        DateTimeOffset OccurredAt,
        bool Hidden = false) : IDomainEvent;
}