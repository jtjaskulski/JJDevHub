using JJDevHub.Shared.Kernel;

namespace News.Domain
{
    [EventName("news.article-created.v1")]
    public sealed record ArticleCreated(
        Slug Slug,
        LocalizedText Title,
        LocalizedText Body,
        Visibility Visibility,
        DateTimeOffset OccurredAt) : IDomainEvent;
}