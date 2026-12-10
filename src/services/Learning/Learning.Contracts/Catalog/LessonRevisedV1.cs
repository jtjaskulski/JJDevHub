using JJDevHub.Shared.Kernel;

namespace Learning.Contracts.Catalog
{
    [EventName("learning.lesson-revised.v1")]
    public sealed record LessonRevisedV1(
        string Slug,
        string TitlePl,
        string TitleEn,
        string BodyPl,
        string BodyEn,
        string Visibility,
        int Order,
        DateTimeOffset OccurredAt);
}