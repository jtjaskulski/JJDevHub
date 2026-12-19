namespace News.Application.Ports
{
    public sealed record ArticlePointer(string Slug, Guid ArticleId, string StreamId);
}