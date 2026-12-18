namespace Learning.Application.ReadModels
{
    public sealed record TechnologyPage(
        string Slug,
        string Name,
        IReadOnlyList<CourseByTechnology> Courses);
}