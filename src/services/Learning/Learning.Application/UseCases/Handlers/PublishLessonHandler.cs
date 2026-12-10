using JJDevHub.Shared.Kernel;

using Learning.Application.Ports;
using Learning.Application.UseCases.Commands;
using Learning.Contracts;
using Learning.Contracts.Catalog;
using Learning.Domain;

namespace Learning.Application.UseCases.Handlers
{
    public sealed class PublishLessonHandler(
        ILessonRepository lessons,
        ICourseRepository courses,
        IUnitOfWork unitOfWork,
        TimeProvider clock,
        IOutbox outbox,
        ICorrelationId correlationId,
        ICurrentActor actor)
    {
        public async Task<Result<Guid>> HandleAsync(PublishLessonCommand command, CancellationToken cancellationToken)
        {
            if (!actor.IsOwner)
            {
                return Result<Guid>.Fail(ResultErrorKind.Forbidden, "learning.owner.required");
            }

            Result<string?> level = LevelOf(command.Level);
            if (!level.IsSuccess)
            {
                return Result<Guid>.Fail(level.Error);
            }

            Course? course = await courses.GetBySlugAsync(command.CourseSlug, cancellationToken);
            if (course is null)
            {
                return Result<Guid>.Fail(ResultErrorKind.NotFound, "learning.course.missing");
            }

            Result<Lesson> published = ToLesson(command, course.Slug);
            if (!published.IsSuccess)
            {
                return Result<Guid>.Fail(published.Error);
            }

            Lesson lesson = published.Value;
            await lessons.AddAsync(lesson, cancellationToken);
            await EnqueueAsync(lesson, level.Value, cancellationToken);
            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (UniqueSlugException)
            {
                return Result<Guid>.Fail(ResultErrorKind.Conflict, "learning.slug.taken");
            }
            catch (UniqueOrderException)
            {
                return Result<Guid>.Fail(ResultErrorKind.Conflict, "learning.lesson.order_taken");
            }

            return Result<Guid>.Ok(lesson.Id);
        }

        private static Result<LocalizedText> BodyOf(string polish, string english)
        {
            if (string.IsNullOrWhiteSpace(polish) && string.IsNullOrWhiteSpace(english))
            {
                return Result<LocalizedText>.Ok(LocalizedText.Empty);
            }

            return LocalizedText.Create(polish, english);
        }

        private static Result<string?> LevelOf(string? level)
        {
            if (string.IsNullOrWhiteSpace(level))
            {
                return Result<string?>.Ok(null);
            }

            if (level is "intro" or "core" or "extra")
            {
                return Result<string?>.Ok(level);
            }

            return Result<string?>.Fail(ResultErrorKind.Invalid, "learning.lesson.level_unknown");
        }

        private Result<Lesson> ToLesson(PublishLessonCommand command, Slug courseSlug)
        {
            Result<Slug> slug = Slug.Create(command.Slug);
            if (!slug.IsSuccess)
            {
                return Result<Lesson>.Fail(slug.Error);
            }

            Result<LocalizedText> title = LocalizedText.Create(command.TitlePl, command.TitleEn);
            if (!title.IsSuccess)
            {
                return Result<Lesson>.Fail(title.Error);
            }

            Result<LocalizedText> body = BodyOf(command.BodyPl, command.BodyEn);
            if (!body.IsSuccess)
            {
                return Result<Lesson>.Fail(body.Error);
            }

            Result<Visibility> visibility = VisibilityParser.Parse(command.Visibility);
            if (!visibility.IsSuccess)
            {
                return Result<Lesson>.Fail(visibility.Error);
            }

            return Lesson.Publish(
                slug.Value,
                title.Value,
                body.Value,
                courseSlug,
                visibility.Value,
                command.Order,
                clock);
        }

        private Task EnqueueAsync(Lesson lesson, string? level, CancellationToken cancellationToken)
        {
            string slug = lesson.Slug.Value;
            DateTimeOffset occurredAt = clock.GetUtcNow();
            return EnqueueAsync(
                KafkaTopics.Catalog,
                slug,
                new LessonPublishedV2(
                    slug,
                    lesson.CourseSlug.Value,
                    lesson.Name.Polish ?? "",
                    lesson.Name.English ?? "",
                    VisibilityParser.Format(lesson.Visibility),
                    lesson.Order,
                    occurredAt,
                    level),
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