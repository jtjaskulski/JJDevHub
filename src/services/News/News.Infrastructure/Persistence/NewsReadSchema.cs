using Npgsql;

namespace News.Infrastructure.Persistence
{
    public static class NewsReadSchema
    {
        public const string ConsumerName = "news-projector";

        private const string Sql =
            """
            CREATE TABLE IF NOT EXISTS inbox_messages (
                consumer text NOT NULL,
                message_id uuid NOT NULL,
                PRIMARY KEY (consumer, message_id)
            );

            CREATE TABLE IF NOT EXISTS article_document (
                slug text PRIMARY KEY,
                payload jsonb NOT NULL,
                visibility text NOT NULL,
                version integer NOT NULL,
                updated_at timestamptz NOT NULL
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
                throw new InvalidOperationException("Brak connection stringa news-read.");
            }

            return connectionString;
        }
    }
}