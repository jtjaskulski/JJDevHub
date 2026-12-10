using JJDevHub.Shared.Kernel;

namespace Learning.Contracts.Catalog
{
    [EventName("learning.lesson-published.v2")]
    public sealed record LessonPublishedV2(
        string Slug,
        string CourseSlug,
        string TitlePl,
        string TitleEn,
        string Visibility,
        int Order,
        DateTimeOffset OccurredAt,
        string? Level);
}