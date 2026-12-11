using JJDevHub.Shared.Kernel;

namespace Learning.Contracts.Catalog
{
    [EventName("learning.lesson-published.v1")]
    public sealed record LessonPublishedV1(
        string Slug,
        string CourseSlug,
        string TitlePl,
        string TitleEn,
        string Visibility,
        int Order,
        DateTimeOffset OccurredAt);
}