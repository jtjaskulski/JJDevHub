using JJDevHub.Shared.Kernel;

namespace News.Domain
{
    [EventName("news.article-revised.v1")]
    public sealed record ArticleRevised(
        LocalizedText Title,
        LocalizedText Body,
        Visibility Visibility,
        DateTimeOffset OccurredAt) : IDomainEvent;
}