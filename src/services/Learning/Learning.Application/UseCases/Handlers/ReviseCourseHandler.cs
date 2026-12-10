using JJDevHub.Shared.Kernel;

using Learning.Application.Ports;
using Learning.Application.UseCases.Commands;
using Learning.Domain;

namespace Learning.Application.UseCases.Handlers
{
    public sealed class ReviseCourseHandler(
        ICourseRepository courses,
        IUnitOfWork unitOfWork,
        ICurrentActor actor)
    {
        public async Task<Result<int>> HandleAsync(ReviseCourseCommand command, CancellationToken cancellationToken)
        {
            if (!actor.IsOwner)
            {
                return Result<int>.Fail(ResultErrorKind.Forbidden, "learning.owner.required");
            }

            Course? course = await courses.GetBySlugAsync(command.Slug, cancellationToken);
            if (course is null)
            {
                return Result<int>.Fail(ResultErrorKind.NotFound, "learning.course.missing");
            }

            if (course.Version != command.ExpectedVersion)
            {
                return Result<int>.Fail(ResultErrorKind.Conflict, "learning.version.conflict");
            }

            Result<LocalizedText> title = LocalizedText.Create(command.TitlePl, command.TitleEn);
            if (!title.IsSuccess)
            {
                return Result<int>.Fail(title.Error);
            }

            Result renamed = course.ChangeName(title.Value);
            if (!renamed.IsSuccess)
            {
                return Result<int>.Fail(renamed.Error);
            }

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (ConcurrencyConflictException)
            {
                return Result<int>.Fail(ResultErrorKind.Conflict, "learning.version.conflict");
            }

            return Result<int>.Ok(course.Version);
        }
    }
}