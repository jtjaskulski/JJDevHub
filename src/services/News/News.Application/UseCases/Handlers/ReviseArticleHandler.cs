using JJDevHub.Shared.Kernel;

using News.Application;
using News.Application.Ports;
using News.Application.UseCases.Commands;
using News.Domain;

namespace News.Application.UseCases.Handlers
{
    public sealed class ReviseArticleHandler(
        ArticleRecorder recorder,
        TimeProvider clock,
        ICurrentActor actor)
    {
        public async Task<Result<int>> HandleAsync(ReviseArticleCommand command, CancellationToken cancellationToken)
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

            Result<LocalizedText> title = ArticleText.Title(command.TitlePl, command.TitleEn);
            if (!title.IsSuccess)
            {
                return Result<int>.Fail(title.Error);
            }

            Result<LocalizedText> body = ArticleText.Body(command.BodyPl, command.BodyEn);
            if (!body.IsSuccess)
            {
                return Result<int>.Fail(body.Error);
            }

            Result<Visibility> visibility = VisibilityText.Parse(command.Visibility);
            if (!visibility.IsSuccess)
            {
                return Result<int>.Fail(visibility.Error);
            }

            string before = ArticleDocuments.Describe(article);
            Result revised = article.Revise(title.Value, body.Value, visibility.Value, clock);
            if (!revised.IsSuccess)
            {
                return Result<int>.Fail(revised.Error);
            }

            return await recorder.CommitAsync(article, actor.Name, ArticleDocuments.Revised, before, cancellationToken);
        }
    }
}