using JJDevHub.Shared.Kernel;

using Learning.Application.Ports;
using Learning.Application.UseCases.Commands;
using Learning.Domain;

namespace Learning.Application.UseCases.Handlers
{
    public sealed class PublishCategoryHandler(
        ICategoryRepository categories,
        IUnitOfWork unitOfWork,
        TimeProvider clock,
        ICurrentActor actor)
    {
        public async Task<Result<Guid>> HandleAsync(PublishCategoryCommand command, CancellationToken cancellationToken)
        {
            if (!actor.IsOwner)
            {
                return Result<Guid>.Fail(ResultErrorKind.Forbidden, "learning.owner.required");
            }

            Result<Category> published = ToCategory(command);
            if (!published.IsSuccess)
            {
                return Result<Guid>.Fail(published.Error);
            }

            await categories.AddAsync(published.Value, cancellationToken);
            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (UniqueSlugException)
            {
                return Result<Guid>.Fail(ResultErrorKind.Conflict, "learning.slug.taken");
            }

            return Result<Guid>.Ok(published.Value.Id);
        }

        private Result<Category> ToCategory(PublishCategoryCommand command)
        {
            Result<Slug> slug = Slug.Create(command.Slug);
            if (!slug.IsSuccess)
            {
                return Result<Category>.Fail(slug.Error);
            }

            Result<LocalizedText> title = LocalizedText.Create(command.TitlePl, command.TitleEn);
            if (!title.IsSuccess)
            {
                return Result<Category>.Fail(title.Error);
            }

            return Category.Publish(slug.Value, title.Value, clock);
        }
    }
}