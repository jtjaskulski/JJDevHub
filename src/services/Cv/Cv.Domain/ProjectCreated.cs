using JJDevHub.Shared.Kernel;

namespace Cv.Domain
{
    [EventName("cv.project-created.v1")]
    public sealed record ProjectCreated(
        LocalizedText Text,
        IReadOnlyList<Slug> TechnologySlugs,
        DateTimeOffset OccurredAt,
        bool Hidden = false) : IDomainEvent;
}