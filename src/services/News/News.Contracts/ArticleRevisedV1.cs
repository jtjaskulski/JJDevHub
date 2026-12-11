using JJDevHub.Shared.Kernel;

namespace News.Contracts
{
    [EventName("news.article-revised.v1")]
    public sealed record ArticleRevisedV1(
        string Slug,
        string TitlePl,
        string TitleEn,
        string BodyPl,
        string BodyEn,
        string Visibility,
        DateTimeOffset OccurredAt);
}