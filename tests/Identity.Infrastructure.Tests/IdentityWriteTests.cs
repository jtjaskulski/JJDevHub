using Identity.Application;
using Identity.Application.Ports;
using Identity.Application.UseCases.Commands;
using Identity.Application.UseCases.Handlers;
using Identity.Domain;
using Identity.Infrastructure.Persistence;

using JJDevHub.Shared.Kernel;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Npgsql;

using Shouldly;

namespace Identity.Infrastructure.Tests
{
    public sealed class IdentityWriteTests
    {
        private const string Password = "not-a-real-password";

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Seed_twice_leaves_one_owner()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using IdentityPostgres.Running postgres = await IdentityPostgres.StartAsync(cancellationToken);
            await IdentityPostgres.MigrateAsync(postgres.Write, cancellationToken);
            var logs = new CaptureLoggerProvider();
            await using ServiceProvider provider = IdentityPostgres.Provider(postgres.Write, logs);

            await using AsyncServiceScope first = provider.CreateAsyncScope();
            Result firstResult = await first.ServiceProvider.GetRequiredService<SeedOwnerHandler>()
                .HandleAsync(new SeedOwnerCommand("owner@example.com", Password), cancellationToken);
            firstResult.IsSuccess.ShouldBeTrue();

            await using AsyncServiceScope second = provider.CreateAsyncScope();
            Result secondResult = await second.ServiceProvider.GetRequiredService<SeedOwnerHandler>()
                .HandleAsync(new SeedOwnerCommand("other@example.com", Password), cancellationToken);
            secondResult.IsSuccess.ShouldBeTrue();

            await using IdentityDbContext context = IdentityPostgres.Context(postgres.Write);
            List<Account> owners = await context.Accounts
                .Where(account => account.Role == Account.Owner)
                .ToListAsync(cancellationToken);
            owners.Count.ShouldBe(1);
            owners[0].Email.ShouldBe("owner@example.com");
            owners[0].PasswordHash.ShouldNotBe(Password);
            var hasher = new PasswordHasher<Account>();
            hasher.VerifyHashedPassword(owners[0], owners[0].PasswordHash, Password)
                .ShouldNotBe(PasswordVerificationResult.Failed);
            string log = logs.Text();
            log.Contains(Password, StringComparison.Ordinal).ShouldBeFalse();
            log.Contains(owners[0].PasswordHash, StringComparison.Ordinal).ShouldBeFalse();
            await AssertReadHasNoIdentityTablesAsync(postgres.Write, cancellationToken);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Seed_email_taken_when_student_has_email()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using IdentityPostgres.Running postgres = await IdentityPostgres.StartAsync(cancellationToken);
            await IdentityPostgres.MigrateAsync(postgres.Write, cancellationToken);
            await using ServiceProvider provider = IdentityPostgres.Provider(postgres.Write, new CaptureLoggerProvider());
            Result<Account> student = Account.Create("student@example.com", "student-hash", Account.Student, TimeProvider.System);
            student.IsSuccess.ShouldBeTrue();

            await using AsyncServiceScope seedStudent = provider.CreateAsyncScope();
            await seedStudent.ServiceProvider.GetRequiredService<IAccountRepository>()
                .AddAsync(student.Value, cancellationToken);
            await seedStudent.ServiceProvider.GetRequiredService<IUnitOfWork>()
                .SaveChangesAsync(cancellationToken);

            await using AsyncServiceScope seedOwner = provider.CreateAsyncScope();
            Result seeded = await seedOwner.ServiceProvider.GetRequiredService<SeedOwnerHandler>()
                .HandleAsync(new SeedOwnerCommand("student@example.com", Password), cancellationToken);

            seeded.IsSuccess.ShouldBeFalse();
            seeded.Error.Code.ShouldBe("identity.email.taken");
            await using IdentityDbContext context = IdentityPostgres.Context(postgres.Write);
            int owners = await context.Accounts.CountAsync(account => account.Role == Account.Owner, cancellationToken);
            owners.ShouldBe(0);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Second_owner_insert_hits_unique_owner()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using IdentityPostgres.Running postgres = await IdentityPostgres.StartAsync(cancellationToken);
            await IdentityPostgres.MigrateAsync(postgres.Write, cancellationToken);
            await using ServiceProvider provider = IdentityPostgres.Provider(postgres.Write, new CaptureLoggerProvider());
            Account first = Created("one@example.com");
            Account second = Created("two@example.com");

            await using AsyncServiceScope scope = provider.CreateAsyncScope();
            IAccountRepository accounts = scope.ServiceProvider.GetRequiredService<IAccountRepository>();
            IUnitOfWork unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            await accounts.AddAsync(first, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await accounts.AddAsync(second, cancellationToken);
            UniqueOwnerException? conflict = null;
            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (UniqueOwnerException exception)
            {
                conflict = exception;
            }

            conflict.ShouldNotBeNull();
            await using AsyncServiceScope read = provider.CreateAsyncScope();
            IdentityDbContext context = read.ServiceProvider.GetRequiredService<IdentityDbContext>();
            int owners = await context.Accounts.CountAsync(account => account.Role == Account.Owner, cancellationToken);
            owners.ShouldBe(1);
        }

        private static Account Created(string email)
        {
            Result<Account> created = Account.Create(email, "hash-" + email, Account.Owner, TimeProvider.System);
            created.IsSuccess.ShouldBeTrue();
            return created.Value;
        }

        private static async Task AssertReadHasNoIdentityTablesAsync(string write, CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(write);
            await connection.OpenAsync(cancellationToken);
            await using var create = new NpgsqlCommand("CREATE DATABASE identity_read", connection);
            await create.ExecuteNonQueryAsync(cancellationToken);
            var builder = new NpgsqlConnectionStringBuilder(write)
            {
                Database = "identity_read",
            };
            await using var read = new NpgsqlConnection(builder.ConnectionString);
            await read.OpenAsync(cancellationToken);
            const string sql = """
                SELECT COUNT(*)
                FROM information_schema.tables
                WHERE table_schema = 'public'
                  AND table_name IN ('accounts', 'invites')
                """;
            await using var command = new NpgsqlCommand(sql, read);
            object? count = await command.ExecuteScalarAsync(cancellationToken);
            Convert.ToInt32(count, System.Globalization.CultureInfo.InvariantCulture).ShouldBe(0);
        }
    }
}