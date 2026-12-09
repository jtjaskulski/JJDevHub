namespace Learning.Api.Endpoints
{
    public sealed record LessonView(
        string Slug,
        string CourseSlug,
        string? TitlePl,
        string? TitleEn,
        string? BodyPl,
        string? BodyEn,
        int Order,
        string Visibility);
}