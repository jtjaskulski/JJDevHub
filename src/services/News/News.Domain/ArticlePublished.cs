using JJDevHub.Shared.Kernel;

namespace News.Domain
{
    [EventName("news.article-published.v1")]
    public sealed record ArticlePublished(DateTimeOffset OccurredAt) : IDomainEvent;
}