using Learning.Application.ReadModels;

namespace Learning.Application.UseCases.Queries
{
    public sealed record AskCourseQuery(
        string CourseSlug,
        string Question,
        VisibilityScope Scope,
        ContentLanguage Language);
}
