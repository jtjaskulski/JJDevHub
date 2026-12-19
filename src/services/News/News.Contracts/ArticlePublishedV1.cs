using JJDevHub.Shared.Kernel;

namespace News.Contracts
{
    [EventName("news.article-published.v1")]
    public sealed record ArticlePublishedV1(string Slug, DateTimeOffset OccurredAt);
}