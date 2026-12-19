using JJDevHub.Shared.Kernel;

namespace News.Application.Ports
{
    public interface IArticleIndex
    {
        Task<ArticlePointer?> FindAsync(string slug, CancellationToken cancellationToken);

        Task<Result> InsertAsync(ArticlePointer pointer, CancellationToken cancellationToken);
    }
}