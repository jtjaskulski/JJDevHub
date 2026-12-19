using JJDevHub.Shared.Kernel;

using News.Application;
using News.Application.Ports;
using News.Application.UseCases.Commands;
using News.Domain;

namespace News.Application.UseCases.Handlers
{
    public sealed class CreateArticleHandler(
        ArticleRecorder recorder,
        TimeProvider clock,
        ICurrentActor actor)
    {
        public async Task<Result<int>> HandleAsync(CreateArticleCommand command, CancellationToken cancellationToken)
        {
            Result known = ArticleActor.Require(actor);
            if (!known.IsSuccess)
            {
                return Result<int>.Fail(known.Error);
            }

            Result<Slug> slug = Slug.Create(command.Slug);
            if (!slug.IsSuccess)
            {
                return Result<int>.Fail(slug.Error);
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

            Result<Article> created = Article.Create(slug.Value, title.Value, body.Value, visibility.Value, clock);
            if (!created.IsSuccess)
            {
                return Result<int>.Fail(created.Error);
            }

            Result inserted = await recorder.InsertAsync(created.Value, cancellationToken);
            if (!inserted.IsSuccess)
            {
                return Result<int>.Fail(inserted.Error);
            }

            return await recorder.CommitAsync(
                created.Value,
                actor.Name,
                ArticleDocuments.Created,
                null,
                cancellationToken);
        }
    }
}