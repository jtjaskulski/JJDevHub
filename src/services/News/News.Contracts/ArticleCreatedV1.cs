using JJDevHub.Shared.Kernel;

namespace News.Contracts
{
    [EventName("news.article-created.v1")]
    public sealed record ArticleCreatedV1(
        string Slug,
        string TitlePl,
        string TitleEn,
        string BodyPl,
        string BodyEn,
        string Visibility,
        DateTimeOffset OccurredAt);
}