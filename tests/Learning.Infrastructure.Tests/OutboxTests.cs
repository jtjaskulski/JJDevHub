using JJDevHub.Shared.Kernel;

using Learning.Application;
using Learning.Application.Ports;
using Learning.Application.UseCases.Commands;
using Learning.Application.UseCases.Handlers;
using Learning.Contracts;
using Learning.Contracts.Catalog;
using Learning.Contracts.Integration;
using Learning.Domain;
using Learning.Infrastructure.Persistence;
using Learning.Infrastructure.Persistence.Rows;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;

using Npgsql;

using Shouldly;

namespace Learning.Infrastructure.Tests
{
    public sealed class OutboxTests
    {
        [Fact]
        [Trait("Category", "Integration")]
        public async Task Publish_course_writes_course_and_outbox_or_neither()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningPostgres.Running postgres = await LearningPostgres.StartAsync(cancellationToken);
            await LearningPostgres.MigrateAsync(postgres.Write, cancellationToken);
            await using ServiceProvider provider = LearningPostgres.Provider(postgres.Write);
            await LearningPostgres.PublishCategoryAsync(provider, cancellationToken);
            await PublishTechnologyAsync(provider, cancellationToken);

            await using AsyncServiceScope scope = provider.CreateAsyncScope();
            Result<Guid> published = await scope.ServiceProvider.GetRequiredService<PublishCourseHandler>().HandleAsync(
                CourseCommand("basics"),
                cancellationToken);

            published.IsSuccess.ShouldBeTrue();
            await using AsyncServiceScope read = provider.CreateAsyncScope();
            Course? course = await read.ServiceProvider.GetRequiredService<ICourseRepository>()
                .GetBySlugAsync("basics", cancellationToken);
            List<OutboxRow> rows = await RowsAsync(read.ServiceProvider, "basics", cancellationToken);

            course.ShouldNotBeNull();
            rows.Count.ShouldBe(2);
            OutboxRow catalog = rows.Single(row => row.Topic == KafkaTopics.Catalog);
            OutboxRow integration = rows.Single(row => row.Topic == KafkaTopics.Integration);
            AssertPending(catalog, "basics", EventName.For<CoursePublishedV1>());
            AssertPending(integration, "basics", EventName.For<IntegrationStateV1>());
            catalog.MessageId.ShouldNotBe(integration.MessageId);
            catalog.Payload.ShouldNotContain("Learning.Domain");
            catalog.Payload.ShouldNotContain("Version");
            integration.Payload.ShouldNotContain("Learning.Domain");
            CoursePublishedV1 courseEvent = ContractJson.Deserialize<CoursePublishedV1>(catalog.Payload);
            IntegrationStateV1 integrationEvent = ContractJson.Deserialize<IntegrationStateV1>(integration.Payload);
            courseEvent.ShouldBe(new CoursePublishedV1("basics", "dotnet", "Podstawy", "Basics", "public", courseEvent.OccurredAt));
            integrationEvent.ShouldBe(new IntegrationStateV1(
                IntegrationStateV1.CourseKind,
                "basics",
                "Podstawy",
                "Basics",
                false,
                integrationEvent.OccurredAt,
                1));
            AssertSameInstant(courseEvent.OccurredAt, catalog.OccurredAt);
            AssertSameInstant(integrationEvent.OccurredAt, integration.OccurredAt);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Publish_course_writes_course_and_outbox_when_slug_is_rejected()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningPostgres.Running postgres = await LearningPostgres.StartAsync(cancellationToken);
            await LearningPostgres.MigrateAsync(postgres.Write, cancellationToken);
            await using ServiceProvider provider = LearningPostgres.Provider(postgres.Write);
            await LearningPostgres.PublishCategoryAsync(provider, cancellationToken);
            await PublishTechnologyAsync(provider, cancellationToken);

            await using AsyncServiceScope scope = provider.CreateAsyncScope();
            Result<Guid> published = await scope.ServiceProvider.GetRequiredService<PublishCourseHandler>().HandleAsync(
                new PublishCourseCommand("bad slug", "dotnet", "Podstawy", "Basics", "public"),
                cancellationToken);

            published.IsSuccess.ShouldBeFalse();
            published.Error.Code.ShouldBe("learning.slug.invalid");
            await using AsyncServiceScope read = provider.CreateAsyncScope();
            int courses = await read.ServiceProvider.GetRequiredService<LearningDbContext>().Courses.CountAsync(cancellationToken);
            List<OutboxRow> rows = await RowsAsync(read.ServiceProvider, "bad slug", cancellationToken);
            courses.ShouldBe(0);
            rows.Count.ShouldBe(0);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Publish_course_rolls_back_outbox_when_commit_throws()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningPostgres.Running postgres = await LearningPostgres.StartAsync(cancellationToken);
            await LearningPostgres.MigrateAsync(postgres.Write, cancellationToken);
            await using ServiceProvider writer = LearningPostgres.Provider(postgres.Write);
            await LearningPostgres.PublishCategoryAsync(writer, cancellationToken);
            await PublishTechnologyAsync(writer, cancellationToken);
            await using ServiceProvider throwing = RollbackProvider(postgres.Write);

            await using AsyncServiceScope scope = throwing.CreateAsyncScope();
            InvalidOperationException exception = await Should.ThrowAsync<InvalidOperationException>(() =>
                scope.ServiceProvider.GetRequiredService<PublishCourseHandler>().HandleAsync(
                    CourseCommand("basics"),
                    cancellationToken));

            exception.Message.ShouldBe("learning.outbox.forced_rollback");
            await using AsyncServiceScope read = writer.CreateAsyncScope();
            Course? course = await read.ServiceProvider.GetRequiredService<ICourseRepository>()
                .GetBySlugAsync("basics", cancellationToken);
            List<OutboxRow> rows = await RowsAsync(read.ServiceProvider, "basics", cancellationToken);
            course.ShouldBeNull();
            rows.Count.ShouldBe(0);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Revise_lesson_writes_catalog_row_and_skips_integration()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningPostgres.Running postgres = await LearningPostgres.StartAsync(cancellationToken);
            await LearningPostgres.MigrateAsync(postgres.Write, cancellationToken);
            await using ServiceProvider provider = LearningPostgres.Provider(postgres.Write);
            await LearningPostgres.PublishLessonAsync(provider, cancellationToken);

            await using AsyncServiceScope scope = provider.CreateAsyncScope();
            Result<int> revised = await scope.ServiceProvider.GetRequiredService<ReviseLessonHandler>().HandleAsync(
                new ReviseLessonCommand("intro", 1, "Nowa", "New", "# Nowe", "# New", "public", 0, null),
                cancellationToken);

            revised.IsSuccess.ShouldBeTrue();
            await using AsyncServiceScope read = provider.CreateAsyncScope();
            List<OutboxRow> rows = await RowsAsync(read.ServiceProvider, "intro", cancellationToken);
            List<OutboxRow> revision = rows.Where(row => row.Type == EventName.For<LessonRevisedV1>()).ToList();
            revision.Count.ShouldBe(1);
            AssertPending(revision[0], "intro", EventName.For<LessonRevisedV1>());
            revision[0].Topic.ShouldBe(KafkaTopics.Catalog);
            rows.ShouldNotContain(row => row.Topic == KafkaTopics.Integration);
            LessonRevisedV1 revisedEvent = ContractJson.Deserialize<LessonRevisedV1>(revision[0].Payload);
            revisedEvent.ShouldBe(new LessonRevisedV1("intro", "Nowa", "New", "# Nowe", "# New", "public", 0, revisedEvent.OccurredAt));
            AssertSameInstant(revisedEvent.OccurredAt, revision[0].OccurredAt);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Publish_technology_writes_catalog_and_integration_rows()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningPostgres.Running postgres = await LearningPostgres.StartAsync(cancellationToken);
            await LearningPostgres.MigrateAsync(postgres.Write, cancellationToken);
            await using ServiceProvider provider = LearningPostgres.Provider(postgres.Write);
            await LearningPostgres.PublishCategoryAsync(provider, cancellationToken);
            await PublishTechnologyAsync(provider, cancellationToken);

            await using AsyncServiceScope read = provider.CreateAsyncScope();
            List<OutboxRow> rows = await RowsAsync(read.ServiceProvider, "dotnet", cancellationToken);

            rows.Count.ShouldBe(2);
            OutboxRow catalog = rows.Single(row => row.Topic == KafkaTopics.Catalog);
            OutboxRow integration = rows.Single(row => row.Topic == KafkaTopics.Integration);
            AssertPending(catalog, "dotnet", EventName.For<TechnologyPublishedV1>());
            AssertPending(integration, "dotnet", EventName.For<IntegrationStateV1>());
            IntegrationStateV1 integrationEvent = ContractJson.Deserialize<IntegrationStateV1>(integration.Payload);
            integrationEvent.ShouldBe(new IntegrationStateV1(
                IntegrationStateV1.TechnologyKind,
                "dotnet",
                "C#",
                "C#",
                false,
                integrationEvent.OccurredAt,
                1));
            AssertSameInstant(integrationEvent.OccurredAt, integration.OccurredAt);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Publish_lesson_writes_catalog_row_only()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningPostgres.Running postgres = await LearningPostgres.StartAsync(cancellationToken);
            await LearningPostgres.MigrateAsync(postgres.Write, cancellationToken);
            await using ServiceProvider provider = LearningPostgres.Provider(postgres.Write);
            await LearningPostgres.PublishLessonAsync(provider, cancellationToken);

            await using AsyncServiceScope read = provider.CreateAsyncScope();
            List<OutboxRow> rows = await RowsAsync(read.ServiceProvider, "intro", cancellationToken);

            rows.Count.ShouldBe(1);
            AssertPending(rows[0], "intro", EventName.For<LessonPublishedV2>(), 2);
            rows[0].Topic.ShouldBe(KafkaTopics.Catalog);
            LessonPublishedV2 publishedEvent = ContractJson.Deserialize<LessonPublishedV2>(rows[0].Payload);
            publishedEvent.ShouldBe(new LessonPublishedV2("intro", "basics", "Wstęp", "Intro", "public", 0, publishedEvent.OccurredAt, null));
            AssertSameInstant(publishedEvent.OccurredAt, rows[0].OccurredAt);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Duplicate_course_slug_keeps_previous_outbox_count()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningPostgres.Running postgres = await LearningPostgres.StartAsync(cancellationToken);
            await LearningPostgres.MigrateAsync(postgres.Write, cancellationToken);
            await using ServiceProvider provider = LearningPostgres.Provider(postgres.Write);
            await LearningPostgres.PublishCategoryAsync(provider, cancellationToken);
            await PublishTechnologyAsync(provider, cancellationToken);
            await using AsyncServiceScope first = provider.CreateAsyncScope();
            Result<Guid> published = await first.ServiceProvider.GetRequiredService<PublishCourseHandler>().HandleAsync(
                CourseCommand("basics"),
                cancellationToken);
            if (!published.IsSuccess)
            {
                throw new InvalidOperationException(published.Error.Code);
            }

            await using AsyncServiceScope second = provider.CreateAsyncScope();
            Result<Guid> taken = await second.ServiceProvider.GetRequiredService<PublishCourseHandler>().HandleAsync(
                CourseCommand("basics"),
                cancellationToken);

            taken.IsSuccess.ShouldBeFalse();
            taken.Error.Code.ShouldBe("learning.slug.taken");
            await using AsyncServiceScope read = provider.CreateAsyncScope();
            List<OutboxRow> rows = await RowsAsync(read.ServiceProvider, "basics", cancellationToken);
            rows.Count.ShouldBe(2);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Enqueue_without_save_leaves_outbox_empty()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningPostgres.Running postgres = await LearningPostgres.StartAsync(cancellationToken);
            await LearningPostgres.MigrateAsync(postgres.Write, cancellationToken);
            await using ServiceProvider provider = LearningPostgres.Provider(postgres.Write);

            await using AsyncServiceScope scope = provider.CreateAsyncScope();
            DateTimeOffset occurredAt = DateTimeOffset.UtcNow;
            await scope.ServiceProvider.GetRequiredService<IOutbox>().EnqueueAsync(
                new OutboxMessage(
                    Guid.CreateVersion7(),
                    KafkaTopics.Catalog,
                    "basics",
                    EventName.For<CoursePublishedV1>(),
                    1,
                    new CoursePublishedV1("basics", "dotnet", "Podstawy", "Basics", "public", occurredAt),
                    FixedCorrelationId.Value,
                    null,
                    occurredAt),
                cancellationToken);

            await using AsyncServiceScope read = provider.CreateAsyncScope();
            int count = await read.ServiceProvider.GetRequiredService<LearningDbContext>()
                .OutboxMessages.CountAsync(cancellationToken);
            count.ShouldBe(0);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Unpublished_partial_index_lists_outbox_messages()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningPostgres.Running postgres = await LearningPostgres.StartAsync(cancellationToken);
            await LearningPostgres.MigrateAsync(postgres.Write, cancellationToken);

            List<string> definitions = await IndexDefinitionsAsync(postgres.Write, cancellationToken);

            definitions.ShouldContain(definition => definition.Contains("published_at IS NULL", StringComparison.Ordinal));
            definitions.ShouldContain(definition =>
                definition.Contains("UNIQUE", StringComparison.Ordinal)
                && definition.Contains("message_id", StringComparison.Ordinal));
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Outbox_table_is_only_in_learning_write()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningPostgres.Running postgres = await LearningPostgres.StartAsync(cancellationToken);
            await LearningPostgres.MigrateAsync(postgres.Write, cancellationToken);

            long write = await CountTablesAsync(postgres.Write, cancellationToken);
            long read = await CountTablesAsync(postgres.Read, cancellationToken);

            write.ShouldBe(1);
            read.ShouldBe(0);
        }

        [Fact]
        public void Outbox_adapter_does_not_reference_kafka()
        {
            string source = File.ReadAllText(Path.Combine(
                LearningPostgres.RepositoryRoot(),
                "src",
                "services",
                "Learning",
                "Learning.Infrastructure",
                "Adapters",
                "EfOutbox.cs"));

            source.ShouldNotContain("Confluent.Kafka");
            source.ShouldNotContain("Produce");
        }

        private static PublishCourseCommand CourseCommand(string slug)
        {
            return new PublishCourseCommand(slug, "dotnet", "Podstawy", "Basics", "public");
        }

        private static async Task PublishTechnologyAsync(ServiceProvider provider, CancellationToken cancellationToken)
        {
            await using AsyncServiceScope scope = provider.CreateAsyncScope();
            Result<Guid> published = await scope.ServiceProvider.GetRequiredService<PublishTechnologyHandler>().HandleAsync(
                new PublishTechnologyCommand("dotnet", "languages", "C#", "C#"),
                cancellationToken);
            if (!published.IsSuccess)
            {
                throw new InvalidOperationException(published.Error.Code);
            }
        }

        private static async Task<List<OutboxRow>> RowsAsync(
            IServiceProvider services,
            string key,
            CancellationToken cancellationToken)
        {
            LearningDbContext database = services.GetRequiredService<LearningDbContext>();
            return await database.OutboxMessages.AsNoTracking().Where(row => row.Key == key).ToListAsync(cancellationToken);
        }

        private static void AssertPending(OutboxRow row, string key, string type, int schemaVersion = 1)
        {
            row.Key.ShouldBe(key);
            row.Type.ShouldBe(type);
            row.SchemaVersion.ShouldBe(schemaVersion);
            row.PublishedAt.ShouldBeNull();
            row.Attempts.ShouldBe(0);
            row.TraceParent.ShouldBeNull();
            row.LastError.ShouldBeNull();
            row.CorrelationId.ShouldBe(FixedCorrelationId.Value);
            row.MessageId.ShouldNotBe(Guid.Empty);
            row.OccurredAt.Offset.ShouldBe(TimeSpan.Zero);
        }

        private static void AssertSameInstant(DateTimeOffset payload, DateTimeOffset row)
        {
            long gap = Math.Abs((payload - row).Ticks);
            gap.ShouldBeLessThanOrEqualTo(TimeSpan.TicksPerMillisecond);
            payload.ShouldNotBe(default);
        }

        private static ServiceProvider RollbackProvider(string connectionString)
        {
            var services = new ServiceCollection();
            services.AddLearningApplication();
            LearningPostgres.AddOwner(services);
            services.AddLearningPersistence(connectionString);
            services.AddScoped<IUnitOfWork, RollbackBeforeCommit>();
            return services.BuildServiceProvider();
        }

        private static async Task<List<string>> IndexDefinitionsAsync(string connectionString, CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(
                """
                SELECT indexdef
                FROM pg_indexes
                WHERE schemaname = 'public' AND tablename = 'outbox_messages'
                """,
                connection);
            await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            var definitions = new List<string>();
            while (await reader.ReadAsync(cancellationToken))
            {
                definitions.Add(reader.GetString(0));
            }

            return definitions;
        }

        private static async Task<long> CountTablesAsync(string connectionString, CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(
                """
                SELECT COUNT(*)
                FROM information_schema.tables
                WHERE table_schema = 'public' AND table_name = 'outbox_messages'
                """,
                connection);
            object? scalar = await command.ExecuteScalarAsync(cancellationToken);
            if (scalar is not long count)
            {
                throw new InvalidOperationException("Brak liczby tabel.");
            }

            return count;
        }

        private sealed class RollbackBeforeCommit(LearningDbContext context) : IUnitOfWork
        {
            public async Task SaveChangesAsync(CancellationToken cancellationToken)
            {
                await using IDbContextTransaction transaction = await context.Database.BeginTransactionAsync(cancellationToken);
                await context.SaveChangesAsync(cancellationToken);
                await transaction.RollbackAsync(cancellationToken);
                throw new InvalidOperationException("learning.outbox.forced_rollback");
            }
        }
    }
}