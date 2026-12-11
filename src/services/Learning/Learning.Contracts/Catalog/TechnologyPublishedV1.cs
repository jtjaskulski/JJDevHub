using JJDevHub.Shared.Kernel;

namespace Learning.Contracts.Catalog
{
    [EventName("learning.technology-published.v1")]
    public sealed record TechnologyPublishedV1(
        string Slug,
        string NamePl,
        string NameEn,
        string CategorySlug,
        DateTimeOffset OccurredAt);
}