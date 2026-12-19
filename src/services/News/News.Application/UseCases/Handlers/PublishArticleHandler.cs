using JJDevHub.Shared.Kernel;

using News.Application;
using News.Application.Ports;
using News.Application.UseCases.Commands;
using News.Domain;

namespace News.Application.UseCases.Handlers
{
    public sealed class PublishArticleHandler(
        ArticleRecorder recorder,
        TimeProvider clock,
        ICurrentActor actor)
    {
        public async Task<Result<int>> HandleAsync(PublishArticleCommand command, CancellationToken cancellationToken)
        {
            Result known = ArticleActor.Require(actor);
            if (!known.IsSuccess)
            {
                return Result<int>.Fail(known.Error);
            }

            Result<Article> loaded = await recorder.LoadAsync(command.Slug, cancellationToken);
            if (!loaded.IsSuccess)
            {
                return Result<int>.Fail(loaded.Error);
            }

            Article article = loaded.Value;
            if (article.Version != command.ExpectedVersion)
            {
                return Result<int>.Fail(ResultErrorKind.Conflict, "stream.version.conflict");
            }

            string before = ArticleDocuments.Describe(article);
            Result published = article.Publish(clock);
            if (!published.IsSuccess)
            {
                return Result<int>.Fail(published.Error);
            }

            return await recorder.CommitAsync(
                article,
                actor.Name,
                ArticleDocuments.Published,
                before,
                cancellationToken);
        }
    }
}