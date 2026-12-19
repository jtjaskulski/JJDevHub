using Npgsql;

namespace JJDevHub.EventStore.Postgres
{
    public static class EventStoreSchema
    {
        private const string Sql =
            """
            CREATE SEQUENCE IF NOT EXISTS stream_position AS bigint START WITH 1;

            CREATE TABLE IF NOT EXISTS stream_events (
                stream_id text NOT NULL,
                version integer NOT NULL,
                position bigint NOT NULL DEFAULT nextval('stream_position'),
                type text NOT NULL,
                payload jsonb NOT NULL,
                occurred_at timestamptz NOT NULL,
                CONSTRAINT stream_events_pkey PRIMARY KEY (stream_id, version),
                CONSTRAINT stream_events_version_positive CHECK (version > 0),
                CONSTRAINT stream_events_position_key UNIQUE (position)
            );

            ALTER SEQUENCE stream_position OWNED BY stream_events.position;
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
                throw new InvalidOperationException("Brak connection stringa strumienia.");
            }

            return connectionString;
        }
    }
}