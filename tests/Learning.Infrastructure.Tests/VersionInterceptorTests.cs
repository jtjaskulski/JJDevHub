using JJDevHub.Shared.Kernel;

using Learning.Application.Ports;
using Learning.Domain;
using Learning.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Npgsql;

using Shouldly;

namespace Learning.Infrastructure.Tests
{
    public sealed class VersionInterceptorTests
    {
        [Fact]
        [Trait("Category", "Integration")]
        public async Task Version_interceptor_bumps_modified_only()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningPostgres.Running postgres = await LearningPostgres.StartAsync(cancellationToken);
            await LearningPostgres.MigrateAsync(postgres.Write, cancellationToken);
            await using ServiceProvider provider = LearningPostgres.Provider(postgres.Write);
            await LearningPostgres.PublishLessonAsync(provider, cancellationToken);

            await using AsyncServiceScope scope = provider.CreateAsyncScope();
            LearningDbContext context = scope.ServiceProvider.GetRequiredService<LearningDbContext>();
            Technology technology = await context.Technologies.SingleAsync(cancellationToken);
            technology.Version.ShouldBe(1);
            int stored = await ReadTechnologyVersionAsync(postgres.Write, cancellationToken);
            stored.ShouldBe(1);

            Result<LocalizedText> name = LocalizedText.Create("Nowa", "New");
            if (!name.IsSuccess)
            {
                throw new InvalidOperationException(name.Error.Code);
            }

            Result renamed = technology.ChangeName(name.Value);
            if (!renamed.IsSuccess)
            {
                throw new InvalidOperationException(renamed.Error.Code);
            }

            await context.SaveChangesAsync(cancellationToken);
            technology.Version.ShouldBe(2);
            stored = await ReadTechnologyVersionAsync(postgres.Write, cancellationToken);
            stored.ShouldBe(2);

            await context.SaveChangesAsync(cancellationToken);
            technology.Version.ShouldBe(2);
            stored = await ReadTechnologyVersionAsync(postgres.Write, cancellationToken);
            stored.ShouldBe(2);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Version_interceptor_skips_student_progress()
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

            var completedAt = new DateTimeOffset(2026, 11, 27, 18, 0, 0, TimeSpan.Zero);
            await using AsyncServiceScope scope = provider.CreateAsyncScope();
            IServiceProvider services = scope.ServiceProvider;
            await services.GetRequiredService<IStudentProgressStore>().AddAsync(
                StudentProgress.Complete("student", slug.Value, completedAt),
                cancellationToken);
            await services.GetRequiredService<IUnitOfWork>().SaveChangesAsync(cancellationToken);
            StudentProgress? stored = await services.GetRequiredService<IStudentProgressStore>()
                .GetAsync("student", "intro", cancellationToken);

            stored.ShouldNotBeNull();
            stored.CompletedAt.ShouldBe(completedAt);
        }

        private static async Task<int> ReadTechnologyVersionAsync(string connectionString, CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(
                """
                SELECT version
                FROM technologies
                WHERE slug = 'dotnet'
                """,
                connection);
            object? scalar = await command.ExecuteScalarAsync(cancellationToken);
            if (scalar is not int version)
            {
                throw new InvalidOperationException("Brak wersji.");
            }

            return version;
        }
    }
}