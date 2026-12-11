namespace News.Api.Endpoints
{
    public sealed record CreateArticleRequest(
        string Slug,
        string TitlePl,
        string TitleEn,
        string BodyPl,
        string BodyEn,
        string Visibility) : IIdempotentRequest;
}