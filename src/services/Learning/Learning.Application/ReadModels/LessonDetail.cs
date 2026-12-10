namespace Learning.Application.ReadModels
{
    public sealed record LessonDetail(
        string Slug,
        string? CourseSlug,
        string Title,
        string Html,
        int Order,
        string Visibility,
        string? Level);
}