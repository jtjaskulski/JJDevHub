using Npgsql;

namespace Learning.Infrastructure.Read
{
    public static class ReadSchema
    {
        private const string Sql =
            """
            CREATE TABLE IF NOT EXISTS inbox_messages (
                consumer text NOT NULL,
                message_id uuid NOT NULL,
                PRIMARY KEY (consumer, message_id)
            );

            CREATE TABLE IF NOT EXISTS catalog_document (
                kind text NOT NULL,
                slug text NOT NULL,
                payload jsonb NOT NULL,
                visibility text NOT NULL,
                updated_at timestamptz NOT NULL,
                PRIMARY KEY (kind, slug)
            );

            ALTER TABLE catalog_document
                ADD COLUMN IF NOT EXISTS version integer NOT NULL DEFAULT 1;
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
                throw new InvalidOperationException("Brak connection stringa learning-read.");
            }

            return connectionString;
        }
    }
}