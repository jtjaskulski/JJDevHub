using JJDevHub.Shared.Kernel;

namespace Learning.Contracts.Catalog
{
    [EventName("learning.course-published.v1")]
    public sealed record CoursePublishedV1(
        string Slug,
        string TechnologySlug,
        string TitlePl,
        string TitleEn,
        string Visibility,
        DateTimeOffset OccurredAt);
}