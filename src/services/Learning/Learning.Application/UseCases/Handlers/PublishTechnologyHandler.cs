using JJDevHub.Shared.Kernel;

using Learning.Application.Ports;
using Learning.Application.UseCases.Commands;
using Learning.Contracts;
using Learning.Contracts.Catalog;
using Learning.Contracts.Integration;
using Learning.Domain;

namespace Learning.Application.UseCases.Handlers
{
    public sealed class PublishTechnologyHandler(
        ITechnologyRepository technologies,
        ICategoryRepository categories,
        IUnitOfWork unitOfWork,
        TimeProvider clock,
        IOutbox outbox,
        ICorrelationId correlationId,
        ICurrentActor actor)
    {
        public async Task<Result<Guid>> HandleAsync(PublishTechnologyCommand command, CancellationToken cancellationToken)
        {
            if (!actor.IsOwner)
            {
                return Result<Guid>.Fail(ResultErrorKind.Forbidden, "learning.owner.required");
            }

            Category? category = await categories.GetBySlugAsync(command.CategorySlug, cancellationToken);
            if (category is null)
            {
                return Result<Guid>.Fail(ResultErrorKind.Invalid, "learning.category.missing");
            }

            Result<Technology> published = ToTechnology(command, category.Slug);
            if (!published.IsSuccess)
            {
                return Result<Guid>.Fail(published.Error);
            }

            Technology technology = published.Value;
            await technologies.AddAsync(technology, cancellationToken);
            await EnqueuePairAsync(technology, cancellationToken);
            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (UniqueSlugException)
            {
                return Result<Guid>.Fail(ResultErrorKind.Conflict, "learning.slug.taken");
            }

            return Result<Guid>.Ok(technology.Id);
        }

        private Result<Technology> ToTechnology(PublishTechnologyCommand command, Slug categorySlug)
        {
            Result<Slug> slug = Slug.Create(command.Slug);
            if (!slug.IsSuccess)
            {
                return Result<Technology>.Fail(slug.Error);
            }

            Result<LocalizedText> title = LocalizedText.Create(command.TitlePl, command.TitleEn);
            if (!title.IsSuccess)
            {
                return Result<Technology>.Fail(title.Error);
            }

            return Technology.Publish(slug.Value, title.Value, categorySlug, clock);
        }

        private async Task EnqueuePairAsync(Technology technology, CancellationToken cancellationToken)
        {
            string slug = technology.Slug.Value;
            string namePl = technology.Name.Polish ?? "";
            string nameEn = technology.Name.English ?? "";
            DateTimeOffset occurredAt = clock.GetUtcNow();
            await EnqueueAsync(
                KafkaTopics.Catalog,
                slug,
                new TechnologyPublishedV1(slug, namePl, nameEn, technology.CategorySlug.Value, occurredAt),
                occurredAt,
                cancellationToken);
            await EnqueueAsync(
                KafkaTopics.Integration,
                slug,
                new IntegrationStateV1(IntegrationStateV1.TechnologyKind, slug, namePl, nameEn, false, occurredAt, technology.Version),
                occurredAt,
                cancellationToken);
        }

        private Task EnqueueAsync<T>(
            string topic,
            string key,
            T payload,
            DateTimeOffset occurredAt,
            CancellationToken cancellationToken)
            where T : class
        {
            return outbox.EnqueueAsync(
                new OutboxMessage(
                    Guid.CreateVersion7(),
                    topic,
                    key,
                    EventName.For<T>(),
                    EventName.SchemaVersion<T>(),
                    payload,
                    correlationId.Current,
                    null,
                    occurredAt),
                cancellationToken);
        }
    }
}