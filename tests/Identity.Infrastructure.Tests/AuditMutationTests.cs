using Identity.Infrastructure.Persistence;

using JJDevHub.Audit;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Npgsql;

using Shouldly;

namespace Identity.Infrastructure.Tests
{
    public sealed class AuditMutationTests
    {
        [Fact]
        [Trait("Category", "Integration")]
        public async Task Delete_hits_audit_reject()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using IdentityPostgres.Running postgres = await IdentityPostgres.StartAsync(cancellationToken);
            await IdentityPostgres.MigrateAsync(postgres.Write, cancellationToken);
            await using ServiceProvider provider = IdentityPostgres.Provider(postgres.Write, new CaptureLoggerProvider());
            await InsertAsync(provider, cancellationToken);

            PostgresException exception = await DeleteAsync(postgres.Write, cancellationToken);

            exception.MessageText.ShouldBe(AuditChain.AppendOnlyMessage);
        }

        private static AuditEntry NewEntry()
        {
            return AuditEntry.Create(
                TimeProvider.System.GetUtcNow(),
                "owner-1",
                AuditDocuments.AccountCreatedAction,
                AuditDocuments.AccountType,
                Guid.CreateVersion7(),
                null,
                "{\"email\":\"owner@example.com\",\"role\":\"owner\"}",
                "corr",
                AuditChain.Genesis);
        }

        private static async Task InsertAsync(ServiceProvider provider, CancellationToken cancellationToken)
        {
            await using AsyncServiceScope scope = provider.CreateAsyncScope();
            IdentityDbContext context = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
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