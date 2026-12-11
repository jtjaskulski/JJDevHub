namespace News.Api.Endpoints
{
    public sealed record ReviseArticleRequest(
        string TitlePl,
        string TitleEn,
        string BodyPl,
        string BodyEn,
        string Visibility);
}