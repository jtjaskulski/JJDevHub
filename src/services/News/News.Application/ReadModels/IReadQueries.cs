namespace News.Application.ReadModels
{
    public interface IReadQueries
    {
        Task<IReadOnlyList<ArticleListItem>> ListArticlesAsync(
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken);

        Task<(ArticleDetail Detail, int Version)?> FindArticleAsync(
            string slug,
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken,
            bool includeSource = false);
    }
}