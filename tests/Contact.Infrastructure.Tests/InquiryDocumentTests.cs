using Contact.Contracts;
using Contact.Infrastructure.Read;

using JJDevHub.Shared.Kernel;

using Npgsql;

using Shouldly;

using Testcontainers.PostgreSql;

namespace Contact.Infrastructure.Tests
{
    public sealed class InquiryDocumentTests
    {
        [Fact]
        [Trait("Category", "Integration")]
        public async Task Read_projection_keeps_one_row_per_message_and_lists_newest_first()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            PostgreSqlContainer container = new PostgreSqlBuilder("postgres:18")
                .WithDatabase("contact_read")
                .Build();
            await container.StartAsync(cancellationToken);
            try
            {
                string connectionString = container.GetConnectionString();
                connectionString.ShouldContain("contact_read");
                connectionString.Contains("contact_write", StringComparison.Ordinal).ShouldBeFalse();
                await ContactReadSchema.ApplyAsync(connectionString, cancellationToken);
                DateTimeOffset moment = new(2026, 12, 15, 10, 0, 0, TimeSpan.Zero);
                var older = new StudentInquiryReceivedV1(Guid.CreateVersion7(), "student-1", "old@example.com", "Temat", "starsza", moment);
                var newer = new StudentInquiryReceivedV1(Guid.CreateVersion7(), "student-1", "new@example.com", null, "nowsza", moment.AddMinutes(5));
                var recruiter = new RecruiterInquiryReceivedV1(Guid.CreateVersion7(), "Ada", "ada@example.com", "Dzień dobry", moment);

                bool first = await InquiryDocuments.SaveAsync(connectionString, Delivery(older), cancellationToken);
                bool duplicate = await InquiryDocuments.SaveAsync(connectionString, Delivery(older), cancellationToken);
                bool second = await InquiryDocuments.SaveAsync(connectionString, Delivery(newer), cancellationToken);
                bool third = await InquiryDocuments.SaveAsync(connectionString, Delivery(recruiter), cancellationToken);

                first.ShouldBeTrue();
                duplicate.ShouldBeTrue();
                second.ShouldBeTrue();
                third.ShouldBeTrue();
                (await CountAsync(connectionString, "SELECT COUNT(*) FROM student_inquiry_document", cancellationToken)).ShouldBe(2);
                (await CountAsync(connectionString, "SELECT COUNT(*) FROM recruiter_inquiry_document", cancellationToken)).ShouldBe(1);
                (await CountAsync(connectionString, "SELECT COUNT(*) FROM inbox_messages WHERE consumer = 'contact-projector'", cancellationToken)).ShouldBe(3);
                await using NpgsqlDataSource source = NpgsqlDataSource.Create(connectionString);
                IReadOnlyList<Contact.Application.ReadModels.StudentInquiryItem> students = await new DapperInquiryLists(source).ListStudentsAsync(50, cancellationToken);
                students.Count.ShouldBe(2);
                students[0].Id.ShouldBe(newer.InquiryId);
                students[0].Email.ShouldBe("new@example.com");
                students[1].Id.ShouldBe(older.InquiryId);
                students[0].OccurredAt.ShouldBeGreaterThan(students[1].OccurredAt);
            }
            finally
            {
                await container.DisposeAsync();
            }
        }

        private static InquiryDelivery Delivery(StudentInquiryReceivedV1 fact)
        {
            return new InquiryDelivery(
                fact.InquiryId,
                fact.InquiryId.ToString("D"),
                EventName.For<StudentInquiryReceivedV1>(),
                ContractJson.Serialize(fact),
                1);
        }

        private static InquiryDelivery Delivery(RecruiterInquiryReceivedV1 fact)
        {
            return new InquiryDelivery(
                fact.InquiryId,
                fact.InquiryId.ToString("D"),
                EventName.For<RecruiterInquiryReceivedV1>(),
                ContractJson.Serialize(fact),
                1);
        }

        private static async Task<long> CountAsync(string connectionString, string sql, CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(sql, connection);
            object? value = await command.ExecuteScalarAsync(cancellationToken);
            return value is long count ? count : 0;
        }
    }
}
