namespace News.Infrastructure.Read
{
    public sealed record ArticleState(
        string Slug,
        string TitlePl,
        string TitleEn,
        string BodyPl,
        string BodyEn,
        string Visibility,
        bool IsPublished,
        DateTimeOffset? PublishedAt,
        DateTimeOffset OccurredAt,
        int Version);
}