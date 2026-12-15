using Contact.Application.Ports;
using Contact.Application.UseCases.Commands;
using Contact.Application.UseCases.Handlers;
using Contact.Contracts;
using Contact.Infrastructure.Adapters;
using Contact.Infrastructure.Persistence;
using Contact.Infrastructure.Persistence.Rows;

using EFCore.NamingConventions;

using JJDevHub.Shared.Kernel;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

using Shouldly;

using Testcontainers.PostgreSql;

namespace Contact.Infrastructure.Tests
{
    public sealed class ContactPostgresTests
    {
        [Fact]
        [Trait("Category", "Integration")]
        public async Task Save_commits_inquiry_and_outbox_together()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            PostgreSqlContainer container = new PostgreSqlBuilder("postgres:18")
                .WithDatabase("contact_write")
                .Build();
            await container.StartAsync(cancellationToken);
            try
            {
                string connectionString = container.GetConnectionString();
                connectionString.Contains("identity_write", StringComparison.Ordinal).ShouldBeFalse();
                connectionString.ShouldContain("contact_write");
                await using (ContactDbContext migrate = Context(connectionString))
                {
                    await migrate.Database.MigrateAsync(cancellationToken);
                }

                Guid studentId = await SaveStudentAsync(connectionString, cancellationToken);
                Guid recruiterId = await SaveRecruiterAsync(connectionString, cancellationToken);

                await using ContactDbContext read = Context(connectionString);
                StudentCount(read, studentId).ShouldBe(1);
                RecruiterCount(read, recruiterId).ShouldBe(1);
                string? studentType = await read.OutboxMessages
                    .Where(row => row.MessageId == studentId)
                    .Select(row => row.Type)
                    .SingleAsync(cancellationToken);
                string? recruiterType = await read.OutboxMessages
                    .Where(row => row.MessageId == recruiterId)
                    .Select(row => row.Type)
                    .SingleAsync(cancellationToken);
                studentType.ShouldBe("contact.student-inquiry-received.v1");
                recruiterType.ShouldBe("contact.recruiter-inquiry-received.v1");
                (await read.OutboxMessages.CountAsync(row => row.Key == studentId.ToString("D"), cancellationToken)).ShouldBe(1);

                var reader = new PostgresOutboxReader(connectionString);
                await using IOutboxBatch batch = await reader.LockUnpublishedAsync(cancellationToken);
                batch.Rows.Count.ShouldBe(2);
                await batch.MarkPublishedAsync(new DateTimeOffset(2026, 12, 15, 12, 5, 0, TimeSpan.Zero), cancellationToken);
                await using ContactDbContext after = Context(connectionString);
                int unpublished = await after.OutboxMessages.CountAsync(row => row.PublishedAt == null, cancellationToken);
                unpublished.ShouldBe(0);
            }
            finally
            {
                await container.DisposeAsync();
            }
        }

        private static async Task<Guid> SaveStudentAsync(string connectionString, CancellationToken cancellationToken)
        {
            await using ContactDbContext context = Context(connectionString);
            var handler = new ReceiveStudentInquiryHandler(
                new StudentActor(),
                new EfInquiryRepository(context),
                new EfOutbox(context),
                new EfUnitOfWork(context),
                new FixedCorrelation(),
                Clock());
            Result<Guid> received = await handler.HandleAsync(new ReceiveStudentInquiryCommand("Temat", "Treść"), cancellationToken);
            received.IsSuccess.ShouldBeTrue();
            return received.Value;
        }

        private static async Task<Guid> SaveRecruiterAsync(string connectionString, CancellationToken cancellationToken)
        {
            await using ContactDbContext context = Context(connectionString);
            var handler = new ReceiveRecruiterInquiryHandler(
                new EfInquiryRepository(context),
                new EfOutbox(context),
                new EfUnitOfWork(context),
                new FixedCorrelation(),
                Clock());
            Result<Guid> received = await handler.HandleAsync(
                new ReceiveRecruiterInquiryCommand("Ada", "ada@example.com", "Dzień dobry"),
                cancellationToken);
            received.IsSuccess.ShouldBeTrue();
            return received.Value;
        }

        private static int StudentCount(ContactDbContext context, Guid id)
        {
            return context.StudentInquiries.Count(row => row.Id == id);
        }

        private static int RecruiterCount(ContactDbContext context, Guid id)
        {
            return context.RecruiterInquiries.Count(row => row.Id == id);
        }

        private static ContactDbContext Context(string connectionString)
        {
            var options = new DbContextOptionsBuilder<ContactDbContext>()
                .UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention()
                .Options;
            return new ContactDbContext(options);
        }

        private static FakeTimeProvider Clock()
        {
            var clock = new FakeTimeProvider();
            clock.SetUtcNow(new DateTimeOffset(2026, 12, 15, 12, 0, 0, TimeSpan.Zero));
            return clock;
        }

        private sealed class StudentActor : ICurrentActor
        {
            public string Name => "student-1";

            public bool IsStudent => true;

            public string Email => "student@example.com";
        }

        private sealed class FixedCorrelation : ICorrelationId
        {
            public string Current => "corr-pg";
        }
    }
}