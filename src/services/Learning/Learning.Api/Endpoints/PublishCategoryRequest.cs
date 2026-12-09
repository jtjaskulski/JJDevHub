namespace Learning.Api.Endpoints
{
    public sealed record PublishCategoryRequest(string Slug, string TitlePl, string TitleEn) : IIdempotentRequest;
}