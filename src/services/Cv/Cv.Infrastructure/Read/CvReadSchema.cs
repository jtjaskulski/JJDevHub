using Npgsql;

namespace Cv.Infrastructure.Read
{
    public static class CvReadSchema
    {
        public const string ConsumerName = "cv-learning";

        public const string SectionConsumerName = "cv-sections";

        private const string Sql =
            """
            CREATE TABLE IF NOT EXISTS inbox_messages (
                consumer text NOT NULL,
                message_id uuid NOT NULL,
                PRIMARY KEY (consumer, message_id)
            );

            CREATE TABLE IF NOT EXISTS technology_copy (
                slug text PRIMARY KEY,
                name_pl text NOT NULL,
                name_en text NOT NULL,
                deleted boolean NOT NULL,
                state_version integer NOT NULL
            );

            CREATE TABLE IF NOT EXISTS section_document (
                kind text NOT NULL,
                id uuid NOT NULL,
                payload jsonb NOT NULL,
                hidden boolean NOT NULL,
                removed boolean NOT NULL,
                version integer NOT NULL,
                PRIMARY KEY (kind, id)
            );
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
                throw new InvalidOperationException("Brak connection stringa cv-read.");
            }

            return connectionString;
        }
    }
}