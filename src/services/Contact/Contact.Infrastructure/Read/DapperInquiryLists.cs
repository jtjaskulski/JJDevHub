using Dapper;

using Contact.Application.ReadModels;

using Npgsql;

namespace Contact.Infrastructure.Read
{
    public sealed class DapperInquiryLists(NpgsqlDataSource dataSource) : IInquiryLists
    {
        private const string StudentsSql =
            """
            SELECT inquiry_id AS "Id",
                   student_id AS "StudentId",
                   email AS "Email",
                   topic AS "Topic",
                   message AS "Message",
                   occurred_at AS "OccurredAt"
            FROM student_inquiry_document
            ORDER BY occurred_at DESC, inquiry_id DESC
            LIMIT @take
            """;

        private const string RecruitersSql =
            """
            SELECT inquiry_id AS "Id",
                   name AS "Name",
                   email AS "Email",
                   message AS "Message",
                   occurred_at AS "OccurredAt"
            FROM recruiter_inquiry_document
            ORDER BY occurred_at DESC, inquiry_id DESC
            LIMIT @take
            """;

        public async Task<IReadOnlyList<StudentInquiryItem>> ListStudentsAsync(int take, CancellationToken cancellationToken)
        {
            await using NpgsqlConnection connection = await dataSource.OpenConnectionAsync(cancellationToken);
            var definition = new CommandDefinition(StudentsSql, new { take }, cancellationToken: cancellationToken);
            IEnumerable<StudentRow> rows = await connection.QueryAsync<StudentRow>(definition);
            var items = new List<StudentInquiryItem>();
            foreach (StudentRow row in rows)
            {
                items.Add(new StudentInquiryItem(row.Id, row.StudentId, row.Email, row.Topic, row.Message, Utc(row.OccurredAt)));
            }

            return items;
        }

        public async Task<IReadOnlyList<RecruiterInquiryItem>> ListRecruitersAsync(int take, CancellationToken cancellationToken)
        {
            await using NpgsqlConnection connection = await dataSource.OpenConnectionAsync(cancellationToken);
            var definition = new CommandDefinition(RecruitersSql, new { take }, cancellationToken: cancellationToken);
            IEnumerable<RecruiterRow> rows = await connection.QueryAsync<RecruiterRow>(definition);
            var items = new List<RecruiterInquiryItem>();
            foreach (RecruiterRow row in rows)
            {
                items.Add(new RecruiterInquiryItem(row.Id, row.Name, row.Email, row.Message, Utc(row.OccurredAt)));
            }

            return items;
        }

        private static DateTimeOffset Utc(DateTime occurredAt)
        {
            return new DateTimeOffset(DateTime.SpecifyKind(occurredAt, DateTimeKind.Utc));
        }

        private sealed record StudentRow(Guid Id, string StudentId, string Email, string? Topic, string Message, DateTime OccurredAt);

        private sealed record RecruiterRow(Guid Id, string Name, string Email, string Message, DateTime OccurredAt);
    }
}
