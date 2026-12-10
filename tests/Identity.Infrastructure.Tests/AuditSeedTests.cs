using Identity.Application.UseCases.Commands;
using Identity.Application.UseCases.Handlers;
using Identity.Domain;
using Identity.Infrastructure.Persistence;

using JJDevHub.Audit;
using JJDevHub.Shared.Kernel;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

namespace Identity.Infrastructure.Tests
{
    public sealed class AuditSeedTests
    {
        private const string Password = "not-a-real-password";

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Seed_audit_row_omits_password_hash()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using IdentityPostgres.Running postgres = await IdentityPostgres.StartAsync(cancellationToken);
            await IdentityPostgres.MigrateAsync(postgres.Write, cancellationToken);
            await using ServiceProvider provider = IdentityPostgres.Provider(postgres.Write, new CaptureLoggerProvider());
            await using AsyncServiceScope scope = provider.CreateAsyncScope();
            Result result = await scope.ServiceProvider.GetRequiredService<SeedOwnerHandler>()
                .HandleAsync(new SeedOwnerCommand("owner@example.com", Password), cancellationToken);
            result.IsSuccess.ShouldBeTrue();

            await using IdentityDbContext context = IdentityPostgres.Context(postgres.Write);
            Account account = await context.Accounts.SingleAsync(cancellationToken);
            AuditEntry row = await context.AuditEntries.SingleAsync(cancellationToken);
            string? after = row.After;

            row.Actor.ShouldBe(AuditActors.Seed);
            row.Before.ShouldBeNull();
            after.ShouldNotBeNull();
            after.Contains("passwordHash", StringComparison.Ordinal).ShouldBeFalse();
            after.Contains(account.PasswordHash, StringComparison.Ordinal).ShouldBeFalse();
            after.Contains(Password, StringComparison.Ordinal).ShouldBeFalse();
        }
    }
}