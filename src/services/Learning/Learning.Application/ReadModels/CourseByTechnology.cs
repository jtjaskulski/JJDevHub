namespace Learning.Application.ReadModels
{
    public sealed record CourseByTechnology(
        string Slug,
        string TechnologySlug,
        string Title,
        string Visibility,
        int LessonCount);
}