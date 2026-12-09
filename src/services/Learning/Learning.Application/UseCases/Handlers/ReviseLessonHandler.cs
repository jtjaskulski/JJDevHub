using JJDevHub.Shared.Kernel;

using Learning.Application.Ports;
using Learning.Application.UseCases.Commands;
using Learning.Domain;

namespace Learning.Application.UseCases.Handlers
{
    public sealed class ReviseLessonHandler(ILessonRepository lessons, IUnitOfWork unitOfWork)
    {
        public async Task<Result<int>> HandleAsync(ReviseLessonCommand command, CancellationToken cancellationToken)
        {
            Lesson? lesson = await lessons.GetBySlugAsync(command.Slug, cancellationToken);
            if (lesson is null)
            {
                return Result<int>.Fail(ResultErrorKind.NotFound, "learning.lesson.missing");
            }

            if (command.NewSlug is not null)
            {
                Result refused = RefuseSlug(lesson, command.NewSlug);
                return Result<int>.Fail(refused.Error);
            }

            if (lesson.Version != command.ExpectedVersion)
            {
                return Result<int>.Fail(ResultErrorKind.Conflict, "learning.version.conflict");
            }

            Result revised = Apply(lesson, command);
            if (!revised.IsSuccess)
            {
                return Result<int>.Fail(revised.Error);
            }

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (ConcurrencyConflictException)
            {
                return Result<int>.Fail(ResultErrorKind.Conflict, "learning.version.conflict");
            }
            catch (UniqueOrderException)
            {
                return Result<int>.Fail(ResultErrorKind.Conflict, "learning.lesson.order_taken");
            }

            return Result<int>.Ok(lesson.Version);
        }

        private static Result<LocalizedText> BodyOf(string polish, string english)
        {
            if (string.IsNullOrWhiteSpace(polish) && string.IsNullOrWhiteSpace(english))
            {
                return Result<LocalizedText>.Ok(LocalizedText.Empty);
            }

            return LocalizedText.Create(polish, english);
        }

        private static Result RefuseSlug(Lesson lesson, string newSlug)
        {
            Result<Slug> slug = Slug.Create(newSlug);
            if (!slug.IsSuccess)
            {
                return Result.Fail(slug.Error);
            }

            return lesson.ChangeSlug(slug.Value);
        }

        private static Result Apply(Lesson lesson, ReviseLessonCommand command)
        {
            Result<LocalizedText> title = LocalizedText.Create(command.TitlePl, command.TitleEn);
            if (!title.IsSuccess)
            {
                return Result.Fail(title.Error);
            }

            Result renamed = lesson.ChangeName(title.Value);
            if (!renamed.IsSuccess)
            {
                return renamed;
            }

            Result<LocalizedText> body = BodyOf(command.BodyPl, command.BodyEn);
            if (!body.IsSuccess)
            {
                return Result.Fail(body.Error);
            }

            Result rewritten = lesson.ChangeBody(body.Value);
            if (!rewritten.IsSuccess)
            {
                return rewritten;
            }

            Result<Visibility> visibility = VisibilityParser.Parse(command.Visibility);
            if (!visibility.IsSuccess)
            {
                return Result.Fail(visibility.Error);
            }

            Result shown = lesson.ChangeVisibility(visibility.Value);
            if (!shown.IsSuccess)
            {
                return shown;
            }

            return lesson.ChangeOrder(command.Order);
        }
    }
}