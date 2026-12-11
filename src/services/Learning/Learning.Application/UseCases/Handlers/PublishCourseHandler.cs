using JJDevHub.Shared.Kernel;

using Learning.Application.Ports;
using Learning.Application.UseCases.Commands;
using Learning.Contracts;
using Learning.Contracts.Catalog;
using Learning.Contracts.Integration;
using Learning.Domain;

namespace Learning.Application.UseCases.Handlers
{
    public sealed class PublishCourseHandler(
        ICourseRepository courses,
        ITechnologyRepository technologies,
        IUnitOfWork unitOfWork,
        TimeProvider clock,
        IOutbox outbox,
        ICorrelationId correlationId,
        ICurrentActor actor)
    {
        public async Task<Result<Guid>> HandleAsync(PublishCourseCommand command, CancellationToken cancellationToken)
        {
            if (!actor.IsOwner)
            {
                return Result<Guid>.Fail(ResultErrorKind.Forbidden, "learning.owner.required");
            }

            Technology? technology = await technologies.GetBySlugAsync(command.TechnologySlug, cancellationToken);
            if (technology is null)
            {
                return Result<Guid>.Fail(ResultErrorKind.NotFound, "learning.technology.missing");
            }

            Result<Course> published = ToCourse(command, technology.Slug);
            if (!published.IsSuccess)
            {
                return Result<Guid>.Fail(published.Error);
            }

            Course course = published.Value;
            await courses.AddAsync(course, cancellationToken);
            await EnqueuePairAsync(course, cancellationToken);
            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (UniqueSlugException)
            {
                return Result<Guid>.Fail(ResultErrorKind.Conflict, "learning.slug.taken");
            }

            return Result<Guid>.Ok(course.Id);
        }

        private Result<Course> ToCourse(PublishCourseCommand command, Slug technologySlug)
        {
            Result<Slug> slug = Slug.Create(command.Slug);
            if (!slug.IsSuccess)
            {
                return Result<Course>.Fail(slug.Error);
            }

            Result<LocalizedText> title = LocalizedText.Create(command.TitlePl, command.TitleEn);
            if (!title.IsSuccess)
            {
                return Result<Course>.Fail(title.Error);
            }

            Result<Visibility> visibility = VisibilityParser.Parse(command.Visibility);
            if (!visibility.IsSuccess)
            {
                return Result<Course>.Fail(visibility.Error);
            }

            return Course.Publish(slug.Value, title.Value, technologySlug, visibility.Value, clock);
        }

        private async Task EnqueuePairAsync(Course course, CancellationToken cancellationToken)
        {
            string slug = course.Slug.Value;
            string titlePl = course.Name.Polish ?? "";
            string titleEn = course.Name.English ?? "";
            string visibility = VisibilityParser.Format(course.Visibility);
            DateTimeOffset occurredAt = clock.GetUtcNow();
            await EnqueueAsync(
                KafkaTopics.Catalog,
                slug,
                new CoursePublishedV1(slug, course.TechnologySlug.Value, titlePl, titleEn, visibility, occurredAt),
                occurredAt,
                cancellationToken);
            await EnqueueAsync(
                KafkaTopics.Integration,
                slug,
                new IntegrationStateV1(IntegrationStateV1.CourseKind, slug, titlePl, titleEn, false, occurredAt, course.Version),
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