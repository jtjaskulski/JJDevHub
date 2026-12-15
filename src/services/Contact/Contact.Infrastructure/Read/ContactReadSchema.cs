using Npgsql;

namespace Contact.Infrastructure.Read
{
    public static class ContactReadSchema
    {
        public const string ProjectorConsumer = "contact-projector";

        public const string SseConsumer = "contact-sse";

        private const string Sql =
            """
            CREATE TABLE IF NOT EXISTS inbox_messages (
                consumer text NOT NULL,
                message_id uuid NOT NULL,
                PRIMARY KEY (consumer, message_id)
            );

            CREATE TABLE IF NOT EXISTS student_inquiry_document (
                inquiry_id uuid PRIMARY KEY,
                student_id text NOT NULL,
                email text NOT NULL,
                topic text NULL,
                message text NOT NULL,
                occurred_at timestamptz NOT NULL
            );

            CREATE INDEX IF NOT EXISTS student_inquiry_document_occurred_at_idx
            ON student_inquiry_document (occurred_at DESC, inquiry_id DESC);

            CREATE TABLE IF NOT EXISTS recruiter_inquiry_document (
                inquiry_id uuid PRIMARY KEY,
                name text NOT NULL,
                email text NOT NULL,
                message text NOT NULL,
                occurred_at timestamptz NOT NULL
            );

            CREATE INDEX IF NOT EXISTS recruiter_inquiry_document_occurred_at_idx
            ON recruiter_inquiry_document (occurred_at DESC, inquiry_id DESC);
            """;

        public static async Task ApplyAsync(string connectionString, CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(Required(connectionString));
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(Sql, connection);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        private static string Required(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Brak connection stringa contact-read.");
            }

            return connectionString;
        }
    }
}
