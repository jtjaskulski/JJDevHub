namespace News.Application.ReadModels
{
    public sealed record ArticleDetail(string Slug, string Title, string Html, string Visibility);
}