using JJDevHub.Shared.Kernel;

using Learning.Application;
using Learning.Application.Ports;
using Learning.Application.UseCases.Commands;
using Learning.Application.UseCases.Handlers;
using Learning.Domain;

using Microsoft.Extensions.DependencyInjection;

using Shouldly;

namespace Learning.Infrastructure.Tests
{
    public sealed class LearningWriteTests
    {
        [Fact]
        [Trait("Category", "Integration")]
        public async Task Migrate_then_publish_technology_roundtrips_slug()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningPostgres.Running postgres = await LearningPostgres.StartAsync(cancellationToken);
            await LearningPostgres.MigrateAsync(postgres.Write, cancellationToken);
            await using ServiceProvider provider = LearningPostgres.Provider(postgres.Write);
            await LearningPostgres.PublishCategoryAsync(provider, cancellationToken);

            await using AsyncServiceScope publish = provider.CreateAsyncScope();
            Result<Guid> published = await publish.ServiceProvider.GetRequiredService<PublishTechnologyHandler>()
                .HandleAsync(new PublishTechnologyCommand("dotnet", "languages", "C#", "C#"), cancellationToken);
            if (!published.IsSuccess)
            {
                throw new InvalidOperationException(published.Error.Code);
            }

            await using AsyncServiceScope read = provider.CreateAsyncScope();
            Technology? stored = await read.ServiceProvider.GetRequiredService<ITechnologyRepository>()
                .GetBySlugAsync("dotnet", cancellationToken);

            stored.ShouldNotBeNull();
            stored.Name.Polish.ShouldBe("C#");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Revise_with_stale_version_returns_conflict()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningPostgres.Running postgres = await LearningPostgres.StartAsync(cancellationToken);
            await LearningPostgres.MigrateAsync(postgres.Write, cancellationToken);
            await using ServiceProvider provider = LearningPostgres.Provider(postgres.Write);
            await LearningPostgres.PublishLessonAsync(provider, cancellationToken);

            await using AsyncServiceScope stale = provider.CreateAsyncScope();
            Lesson? tracked = await stale.ServiceProvider.GetRequiredService<ILessonRepository>()
                .GetBySlugAsync("intro", cancellationToken);
            if (tracked is null)
            {
                throw new InvalidOperationException("learning.lesson.missing");
            }

            await using AsyncServiceScope fresh = provider.CreateAsyncScope();
            Result<int> saved = await fresh.ServiceProvider.GetRequiredService<ReviseLessonHandler>().HandleAsync(
                new ReviseLessonCommand("intro", 1, "Nowa", "New", "# Nowe", "# New", "public", 0, null),
                cancellationToken);
            if (!saved.IsSuccess)
            {
                throw new InvalidOperationException(saved.Error.Code);
            }

            Result<int> conflict = await stale.ServiceProvider.GetRequiredService<ReviseLessonHandler>().HandleAsync(
                new ReviseLessonCommand("intro", 1, "Inna", "Other", "# Inna", "# Other", "public", 0, null),
                cancellationToken);

            conflict.IsSuccess.ShouldBeFalse();
            conflict.Error.Kind.ShouldBe(ResultErrorKind.Conflict);
            conflict.Error.Code.ShouldBe("learning.version.conflict");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Learning_read_has_no_lessons_table()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningPostgres.Running postgres = await LearningPostgres.StartAsync(cancellationToken);
            await LearningPostgres.MigrateAsync(postgres.Write, cancellationToken);

            long tables = await LearningPostgres.CountLessonsAsync(postgres.Read, cancellationToken);

            tables.ShouldBe(0);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Publish_same_order_returns_order_taken()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningPostgres.Running postgres = await LearningPostgres.StartAsync(cancellationToken);
            await LearningPostgres.MigrateAsync(postgres.Write, cancellationToken);
            await using ServiceProvider provider = LearningPostgres.Provider(postgres.Write);
            await LearningPostgres.PublishLessonAsync(provider, cancellationToken);

            await using AsyncServiceScope second = provider.CreateAsyncScope();
            Result<Guid> taken = await second.ServiceProvider.GetRequiredService<PublishLessonHandler>().HandleAsync(
                new PublishLessonCommand("next", "basics", "Dalej", "Next", "# Dalej", "# Next", "public", 0, null),
                cancellationToken);

            taken.IsSuccess.ShouldBeFalse();
            taken.Error.Kind.ShouldBe(ResultErrorKind.Conflict);
            taken.Error.Code.ShouldBe("learning.lesson.order_taken");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Publish_same_order_in_another_course_is_allowed()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningPostgres.Running postgres = await LearningPostgres.StartAsync(cancellationToken);
            await LearningPostgres.MigrateAsync(postgres.Write, cancellationToken);
            await using ServiceProvider provider = LearningPostgres.Provider(postgres.Write);
            await LearningPostgres.PublishLessonAsync(provider, cancellationToken);

            await using AsyncServiceScope scope = provider.CreateAsyncScope();
            IServiceProvider services = scope.ServiceProvider;
            Result<Guid> course = await services.GetRequiredService<PublishCourseHandler>().HandleAsync(
                new PublishCourseCommand("advanced", "dotnet", "Dalej", "Advanced", "public"),
                cancellationToken);
            if (!course.IsSuccess)
            {
                throw new InvalidOperationException(course.Error.Code);
            }

            Result<Guid> lesson = await services.GetRequiredService<PublishLessonHandler>().HandleAsync(
                new PublishLessonCommand("next", "advanced", "Dalej", "Next", "# Dalej", "# Next", "public", 0, null),
                cancellationToken);

            lesson.IsSuccess.ShouldBeTrue();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Second_completion_insert_reads_the_winner()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningPostgres.Running postgres = await LearningPostgres.StartAsync(cancellationToken);
            await LearningPostgres.MigrateAsync(postgres.Write, cancellationToken);
            await using ServiceProvider provider = LearningPostgres.Provider(postgres.Write);
            await LearningPostgres.PublishLessonAsync(provider, cancellationToken);
            Result<Slug> slug = Slug.Create("intro");
            if (!slug.IsSuccess)
            {
                throw new InvalidOperationException(slug.Error.Code);
            }

            var firstAt = new DateTimeOffset(2026, 11, 27, 18, 0, 0, TimeSpan.Zero);
            var secondAt = firstAt.AddMinutes(5);
            await using AsyncServiceScope winner = provider.CreateAsyncScope();
            await using AsyncServiceScope loser = provider.CreateAsyncScope();
            IStudentProgressStore winnerStore = winner.ServiceProvider.GetRequiredService<IStudentProgressStore>();
            IStudentProgressStore loserStore = loser.ServiceProvider.GetRequiredService<IStudentProgressStore>();
            StudentProgress? winnerRead = await winnerStore.GetAsync("student", "intro", cancellationToken);
            StudentProgress? loserRead = await loserStore.GetAsync("student", "intro", cancellationToken);
            winnerRead.ShouldBeNull();
            loserRead.ShouldBeNull();
            await winnerStore.AddAsync(StudentProgress.Complete("student", slug.Value, firstAt), cancellationToken);
            await loserStore.AddAsync(StudentProgress.Complete("student", slug.Value, secondAt), cancellationToken);
            await winner.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(cancellationToken);

            UniqueProgressException? conflict = null;
            try
            {
                await loser.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(cancellationToken);
            }
            catch (UniqueProgressException exception)
            {
                conflict = exception;
            }

            StudentProgress? stored = await loserStore.GetAsync("student", "intro", cancellationToken);
            long rows = await LearningPostgres.CountProgressAsync(postgres.Write, cancellationToken);

            conflict.ShouldNotBeNull();
            stored.ShouldNotBeNull();
            stored.CompletedAt.ShouldBe(firstAt);
            rows.ShouldBe(1);
        }
    }
}