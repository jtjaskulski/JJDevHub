namespace Learning.Api.Endpoints
{
    public sealed record PublishTechnologyRequest(string Slug, string CategorySlug, string TitlePl, string TitleEn) : IIdempotentRequest;
}