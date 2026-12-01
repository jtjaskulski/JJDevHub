namespace Learning.Api.Endpoints
{
    public sealed record CourseView(
        string Slug,
        string TechnologySlug,
        string? TitlePl,
        string? TitleEn,
        string Visibility);
}