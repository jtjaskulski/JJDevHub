namespace Learning.Api.Endpoints
{
    public sealed record PublishCourseRequest(
        string Slug,
        string TechnologySlug,
        string TitlePl,
        string TitleEn,
        string Visibility) : IIdempotentRequest;
}