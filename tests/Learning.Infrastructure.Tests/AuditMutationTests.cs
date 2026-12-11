using JJDevHub.Audit;

using Learning.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Npgsql;

using Shouldly;

namespace Learning.Infrastructure.Tests
{
    public sealed class AuditMutationTests
    {
        [Fact]
        [Trait("Category", "Integration")]
        public async Task Delete_hits_audit_reject()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningPostgres.Running postgres = await LearningPostgres.StartAsync(cancellationToken);
            await LearningPostgres.MigrateAsync(postgres.Write, cancellationToken);
            await using ServiceProvider provider = LearningPostgres.Provider(postgres.Write);
            await InsertAsync(provider, cancellationToken);

            PostgresException exception = await DeleteAsync(postgres.Write, cancellationToken);

            exception.MessageText.ShouldBe(AuditChain.AppendOnlyMessage);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Ef_mutation_of_audit_entry_throws()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningPostgres.Running postgres = await LearningPostgres.StartAsync(cancellationToken);
            await LearningPostgres.MigrateAsync(postgres.Write, cancellationToken);
            await using ServiceProvider provider = LearningPostgres.Provider(postgres.Write);
            await using AsyncServiceScope scope = provider.CreateAsyncScope();
            LearningDbContext context = scope.ServiceProvider.GetRequiredService<LearningDbContext>();
            AuditEntry created = NewEntry();
            context.AuditEntries.Add(created);
            await context.SaveChangesAsync(cancellationToken);
            context.Entry(created).Property(entry => entry.Actor).CurrentValue = "tampered";

            InvalidOperationException exception = await Should.ThrowAsync<InvalidOperationException>(
                () => context.SaveChangesAsync(cancellationToken));

            exception.Message.ShouldBe(AuditChain.AppendOnlyMessage);
        }

        private static AuditEntry NewEntry()
        {
            return AuditEntry.Create(
                TimeProvider.System.GetUtcNow(),
                "owner-1",
                AuditDocuments.LessonRevisedAction,
                AuditDocuments.LessonType,
                Guid.CreateVersion7(),
                null,
                "{\"slug\":\"intro\"}",
                "corr",
                AuditChain.Genesis);
        }

        private static async Task InsertAsync(ServiceProvider provider, CancellationToken cancellationToken)
        {
            await using AsyncServiceScope scope = provider.CreateAsyncScope();
            LearningDbContext context = scope.ServiceProvider.GetRequiredService<LearningDbContext>();
            context.AuditEntries.Add(NewEntry());
            await context.SaveChangesAsync(cancellationToken);
        }

        private static async Task<PostgresException> DeleteAsync(string connectionString, CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand("DELETE FROM audit_entries", connection);
            return await Should.ThrowAsync<PostgresException>(() => command.ExecuteNonQueryAsync(cancellationToken));
        }

    }
}