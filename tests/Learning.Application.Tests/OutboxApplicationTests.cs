using System.Diagnostics;

using JJDevHub.Audit;
using JJDevHub.Shared.Kernel;
using JJDevHub.Testing;

using Learning.Application;
using Learning.Application.Ports;
using Learning.Application.Tests.Memory;
using Learning.Application.UseCases.Commands;
using Learning.Application.UseCases.Handlers;
using Learning.Contracts;
using Learning.Contracts.Catalog;
using Learning.Contracts.Integration;
using Learning.Domain;

using Microsoft.Extensions.Time.Testing;

using Shouldly;

namespace Learning.Application.Tests
{
    public sealed class OutboxApplicationTests
    {
        private static readonly DateTimeOffset At = new(2026, 11, 27, 18, 0, 0, TimeSpan.Zero);

        [Fact]
        public async Task Publish_course_enqueues_catalog_and_integration_before_save()
        {
            var technologies = new MemoryTechnologyRepository();
            var courses = new MemoryCourseRepository();
            var outbox = new RecordingOutbox();
            var unitOfWork = new SaveObservingUnitOfWork(outbox);
            var correlation = new StaticCorrelation("correlation-from-the-port");
            await technologies.AddAsync(PublishedTechnology(), CancellationToken.None);
            var handler = new PublishCourseHandler(courses, technologies, unitOfWork, Clock(), outbox, correlation, CatalogActor.Owner);
            using var activity = new Activity("learning-outbox");
            activity.Start();

            Result<Guid> published = await handler.HandleAsync(
                new PublishCourseCommand("basics", "dotnet", "Podstawy", "Basics", "public"),
                CancellationToken.None);

            published.IsSuccess.ShouldBeTrue();
            unitOfWork.MessagesAtSave.ShouldBe(2);
            outbox.Messages.Count.ShouldBe(2);
            OutboxMessage catalog = Message(outbox, KafkaTopics.Catalog);
            OutboxMessage integration = Message(outbox, KafkaTopics.Integration);
            catalog.Key.ShouldBe("basics");
            integration.Key.ShouldBe("basics");
            catalog.MessageId.ShouldNotBe(integration.MessageId);
            catalog.Type.ShouldBe(EventName.For<CoursePublishedV1>());
            integration.Type.ShouldBe(EventName.For<IntegrationStateV1>());
            catalog.SchemaVersion.ShouldBe(1);
            integration.SchemaVersion.ShouldBe(1);
            catalog.CorrelationId.ShouldBe("correlation-from-the-port");
            integration.CorrelationId.ShouldBe("correlation-from-the-port");
            catalog.TraceParent.ShouldBeNull();
            integration.TraceParent.ShouldBeNull();
            catalog.OccurredAt.ShouldBe(At);
            integration.OccurredAt.ShouldBe(At);
            catalog.Payload.ShouldBe(new CoursePublishedV1("basics", "dotnet", "Podstawy", "Basics", "public", At));
            integration.Payload.ShouldBe(new IntegrationStateV1(IntegrationStateV1.CourseKind, "basics", "Podstawy", "Basics", false, At, 1));
        }

        [Fact]
        public async Task Publish_course_with_bad_slug_enqueues_nothing()
        {
            var technologies = new MemoryTechnologyRepository();
            var courses = new MemoryCourseRepository();
            var unitOfWork = new RecordingUnitOfWork();
            var outbox = new RecordingOutbox();
            await technologies.AddAsync(PublishedTechnology(), CancellationToken.None);
            var handler = new PublishCourseHandler(
                courses,
                technologies,
                unitOfWork,
                Clock(),
                outbox,
                new FixedCorrelationId(), CatalogActor.Owner);

            Result<Guid> published = await handler.HandleAsync(
                new PublishCourseCommand("bad slug", "dotnet", "Podstawy", "Basics", "public"),
                CancellationToken.None);

            published.IsSuccess.ShouldBeFalse();
            published.Error.Kind.ShouldBe(ResultErrorKind.Invalid);
            published.Error.Code.ShouldBe("learning.slug.invalid");
            unitOfWork.Saves.ShouldBe(0);
            outbox.Messages.Count.ShouldBe(0);
        }

        [Fact]
        public async Task Publish_technology_enqueues_catalog_and_integration_before_save()
        {
            var categories = new MemoryCategoryRepository();
            var technologies = new MemoryTechnologyRepository();
            var outbox = new RecordingOutbox();
            var unitOfWork = new SaveObservingUnitOfWork(outbox);
            await categories.AddAsync(PublishedCategory(), CancellationToken.None);
            var handler = new PublishTechnologyHandler(
                technologies,
                categories,
                unitOfWork,
                Clock(),
                outbox,
                new StaticCorrelation("correlation-from-the-port"),
                CatalogActor.Owner);

            Result<Guid> published = await handler.HandleAsync(
                new PublishTechnologyCommand("dotnet", "languages", "C#", "C#"),
                CancellationToken.None);

            published.IsSuccess.ShouldBeTrue();
            unitOfWork.MessagesAtSave.ShouldBe(2);
            outbox.Messages.Count.ShouldBe(2);
            OutboxMessage catalog = Message(outbox, KafkaTopics.Catalog);
            OutboxMessage integration = Message(outbox, KafkaTopics.Integration);
            catalog.Key.ShouldBe("dotnet");
            integration.Key.ShouldBe("dotnet");
            catalog.MessageId.ShouldNotBe(integration.MessageId);
            catalog.Type.ShouldBe(EventName.For<TechnologyPublishedV1>());
            integration.Type.ShouldBe(EventName.For<IntegrationStateV1>());
            catalog.SchemaVersion.ShouldBe(1);
            catalog.OccurredAt.ShouldBe(At);
            integration.OccurredAt.ShouldBe(At);
            catalog.TraceParent.ShouldBeNull();
            catalog.Payload.ShouldBe(new TechnologyPublishedV1("dotnet", "C#", "C#", "languages", At));
            integration.Payload.ShouldBe(new IntegrationStateV1(IntegrationStateV1.TechnologyKind, "dotnet", "C#", "C#", false, At, 1));
        }

        [Fact]
        public async Task Publish_lesson_enqueues_catalog_only()
        {
            var lessons = new MemoryLessonRepository();
            var courses = new MemoryCourseRepository();
            var outbox = new RecordingOutbox();
            var unitOfWork = new SaveObservingUnitOfWork(outbox);
            await courses.AddAsync(PublishedCourse(), CancellationToken.None);
            var handler = new PublishLessonHandler(
                lessons,
                courses,
                unitOfWork,
                Clock(),
                outbox,
                new FixedCorrelationId(), CatalogActor.Owner);

            Result<Guid> published = await handler.HandleAsync(
                new PublishLessonCommand("intro", "basics", "Wstęp", "Intro", "# Tytuł", "# Title", "public", 0, null),
                CancellationToken.None);

            published.IsSuccess.ShouldBeTrue();
            unitOfWork.MessagesAtSave.ShouldBe(1);
            outbox.Messages.Count.ShouldBe(1);
            OutboxMessage catalog = Message(outbox, KafkaTopics.Catalog);
            catalog.Key.ShouldBe("intro");
            catalog.Type.ShouldBe(EventName.For<LessonPublishedV2>());
            catalog.SchemaVersion.ShouldBe(2);
            catalog.TraceParent.ShouldBeNull();
            catalog.CorrelationId.ShouldBe(FixedCorrelationId.Value);
            catalog.Payload.ShouldBe(new LessonPublishedV2("intro", "basics", "Wstęp", "Intro", "public", 0, At, null));
            outbox.Messages.ShouldNotContain(message => message.Type == EventName.For<LessonPublishedV1>());
            outbox.Messages.ShouldNotContain(message => message.Topic == KafkaTopics.Integration);
        }

        [Fact]
        public async Task Publish_lesson_with_core_level_sends_schema_version_two()
        {
            var lessons = new MemoryLessonRepository();
            var courses = new MemoryCourseRepository();
            var outbox = new RecordingOutbox();
            var unitOfWork = new SaveObservingUnitOfWork(outbox);
            await courses.AddAsync(PublishedCourse(), CancellationToken.None);
            var handler = new PublishLessonHandler(
                lessons,
                courses,
                unitOfWork,
                Clock(),
                outbox,
                new FixedCorrelationId(), CatalogActor.Owner);

            Result<Guid> published = await handler.HandleAsync(
                new PublishLessonCommand("rdzen", "basics", "Rdzeń", "Core", "# Rdzeń", "# Core", "public", 1, "core"),
                CancellationToken.None);

            published.IsSuccess.ShouldBeTrue();
            OutboxMessage catalog = Message(outbox, KafkaTopics.Catalog);
            catalog.Type.ShouldBe("learning.lesson-published.v2");
            catalog.SchemaVersion.ShouldBe(2);
            catalog.Payload.ShouldBe(new LessonPublishedV2("rdzen", "basics", "Rdzeń", "Core", "public", 1, At, "core"));
        }

        [Fact]
        public async Task Intro_level_stays_intro()
        {
            var lessons = new MemoryLessonRepository();
            var courses = new MemoryCourseRepository();
            var outbox = new RecordingOutbox();
            var unitOfWork = new SaveObservingUnitOfWork(outbox);
            await courses.AddAsync(PublishedCourse(), CancellationToken.None);
            var handler = new PublishLessonHandler(
                lessons,
                courses,
                unitOfWork,
                Clock(),
                outbox,
                new FixedCorrelationId(), CatalogActor.Owner);

            Result<Guid> published = await handler.HandleAsync(
                new PublishLessonCommand("wstep", "basics", "Wstęp", "Intro", "# Wstęp", "# Intro", "public", 4, "intro"),
                CancellationToken.None);

            published.IsSuccess.ShouldBeTrue();
            OutboxMessage catalog = Message(outbox, KafkaTopics.Catalog);
            catalog.SchemaVersion.ShouldBe(2);
            catalog.Payload.ShouldBe(new LessonPublishedV2("wstep", "basics", "Wstęp", "Intro", "public", 4, At, "intro"));
        }

        [Fact]
        public async Task Blank_level_is_null_and_not_intro()
        {
            var lessons = new MemoryLessonRepository();
            var courses = new MemoryCourseRepository();
            var outbox = new RecordingOutbox();
            var unitOfWork = new SaveObservingUnitOfWork(outbox);
            await courses.AddAsync(PublishedCourse(), CancellationToken.None);
            var handler = new PublishLessonHandler(
                lessons,
                courses,
                unitOfWork,
                Clock(),
                outbox,
                new FixedCorrelationId(), CatalogActor.Owner);

            Result<Guid> published = await handler.HandleAsync(
                new PublishLessonCommand("petla", "basics", "Pętla", "Loop", "# Pętla", "# Loop", "public", 2, "   "),
                CancellationToken.None);

            published.IsSuccess.ShouldBeTrue();
            OutboxMessage catalog = Message(outbox, KafkaTopics.Catalog);
            catalog.SchemaVersion.ShouldBe(2);
            catalog.Payload.ShouldBe(new LessonPublishedV2("petla", "basics", "Pętla", "Loop", "public", 2, At, null));
        }

        [Fact]
        public async Task Unknown_level_is_not_enqueued()
        {
            var lessons = new MemoryLessonRepository();
            var courses = new MemoryCourseRepository();
            var outbox = new RecordingOutbox();
            var unitOfWork = new SaveObservingUnitOfWork(outbox);
            await courses.AddAsync(PublishedCourse(), CancellationToken.None);
            var handler = new PublishLessonHandler(
                lessons,
                courses,
                unitOfWork,
                Clock(),
                outbox,
                new FixedCorrelationId(), CatalogActor.Owner);

            Result<Guid> published = await handler.HandleAsync(
                new PublishLessonCommand("rdzen", "basics", "Rdzeń", "Core", "# Rdzeń", "# Core", "public", 1, "Intro"),
                CancellationToken.None);

            published.IsSuccess.ShouldBeFalse();
            published.Error.Kind.ShouldBe(ResultErrorKind.Invalid);
            published.Error.Code.ShouldBe("learning.lesson.level_unknown");
            outbox.Messages.Count.ShouldBe(0);
            unitOfWork.MessagesAtSave.ShouldBe(0);
            (await lessons.GetBySlugAsync("rdzen", CancellationToken.None)).ShouldBeNull();
        }

        [Fact]
        public async Task Revise_lesson_enqueues_catalog_only()
        {
            var lessons = new MemoryLessonRepository();
            var outbox = new RecordingOutbox();
            var unitOfWork = new SaveObservingUnitOfWork(outbox);
            await lessons.AddAsync(PublishedLesson(), CancellationToken.None);
            var handler = new ReviseLessonHandler(lessons, unitOfWork, outbox, Clock(), new FixedCorrelationId(), CatalogActor.Owner, new RecordingAudit());

            Result<int> revised = await handler.HandleAsync(
                new ReviseLessonCommand("intro", 1, "Nowa", "New", "# Nowe", "# New", "students", 3, null),
                CancellationToken.None);

            revised.IsSuccess.ShouldBeTrue();
            unitOfWork.MessagesAtSave.ShouldBe(1);
            outbox.Messages.Count.ShouldBe(1);
            OutboxMessage catalog = Message(outbox, KafkaTopics.Catalog);
            catalog.Key.ShouldBe("intro");
            catalog.Type.ShouldBe(EventName.For<LessonRevisedV1>());
            catalog.Topic.ShouldBe(KafkaTopics.Catalog);
            catalog.SchemaVersion.ShouldBe(1);
            catalog.OccurredAt.ShouldBe(At);
            catalog.TraceParent.ShouldBeNull();
            catalog.Payload.ShouldBe(new LessonRevisedV1("intro", "Nowa", "New", "# Nowe", "# New", "students", 3, At));
            outbox.Messages.ShouldNotContain(message => message.Topic == KafkaTopics.Integration);
        }

        private static OutboxMessage Message(RecordingOutbox outbox, string topic)
        {
            return outbox.Messages.Single(message => message.Topic == topic);
        }

        private static FakeTimeProvider Clock()
        {
            return new FakeTimeProvider(At);
        }

        private static Slug SlugOf(string value)
        {
            Result<Slug> slug = Slug.Create(value);
            slug.IsSuccess.ShouldBeTrue();
            return slug.Value;
        }

        private static LocalizedText TextOf(string? polish, string? english)
        {
            Result<LocalizedText> text = LocalizedText.Create(polish, english);
            text.IsSuccess.ShouldBeTrue();
            return text.Value;
        }

        private static Category PublishedCategory()
        {
            Result<Category> published = Category.Publish(SlugOf("languages"), TextOf("Języki", "Languages"), Clock());
            published.IsSuccess.ShouldBeTrue();
            return published.Value;
        }

        private static Technology PublishedTechnology()
        {
            Result<Technology> published = Technology.Publish(
                SlugOf("dotnet"),
                TextOf("C#", "C#"),
                SlugOf("languages"),
                Clock());
            published.IsSuccess.ShouldBeTrue();
            return published.Value;
        }

        private static Course PublishedCourse()
        {
            Result<Course> published = Course.Publish(
                SlugOf("basics"),
                TextOf("Podstawy", "Basics"),
                SlugOf("dotnet"),
                Visibility.Public,
                Clock());
            published.IsSuccess.ShouldBeTrue();
            return published.Value;
        }

        private static Lesson PublishedLesson()
        {
            Result<Lesson> published = Lesson.Publish(
                SlugOf("intro"),
                TextOf("Wstęp", "Intro"),
                TextOf("# Tytuł", "# Title"),
                SlugOf("basics"),
                Visibility.Public,
                0,
                Clock());
            published.IsSuccess.ShouldBeTrue();
            return published.Value;
        }

        private sealed class StaticCorrelation(string current) : ICorrelationId
        {
            public string Current => current;
        }

        private sealed class SaveObservingUnitOfWork(RecordingOutbox outbox) : IUnitOfWork
        {
            public int MessagesAtSave { get; private set; }

            public Task SaveChangesAsync(CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                MessagesAtSave = outbox.Messages.Count;
                return Task.CompletedTask;
            }
        }
    }
}