using Npgsql;

namespace Cv.Infrastructure.Persistence
{
    public static class CvWriteSchema
    {
        private const string Sql =
            """
            CREATE TABLE IF NOT EXISTS section_streams (
                section_id uuid PRIMARY KEY,
                kind text NOT NULL,
                stream_id text NOT NULL UNIQUE
            );

            CREATE UNIQUE INDEX IF NOT EXISTS ux_section_streams_profile
                ON section_streams (kind)
                WHERE kind = 'profile';

            CREATE TABLE IF NOT EXISTS outbox_messages (
                id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                message_id uuid NOT NULL,
                topic character varying(128) NOT NULL,
                key character varying(64) NOT NULL,
                type character varying(128) NOT NULL,
                schema_version integer NOT NULL,
                payload jsonb NOT NULL,
                correlation_id text NULL,
                trace_parent text NULL,
                occurred_at timestamptz NOT NULL,
                published_at timestamptz NULL,
                attempts integer NOT NULL DEFAULT 0,
                last_error text NULL,
                stream_version integer NOT NULL
            );

            CREATE UNIQUE INDEX IF NOT EXISTS ix_outbox_messages_message_id ON outbox_messages (message_id);
            CREATE INDEX IF NOT EXISTS ix_outbox_messages_unpublished ON outbox_messages (id) WHERE published_at IS NULL;

            CREATE TABLE IF NOT EXISTS audit_entries (
                id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                occurred_at timestamptz NOT NULL,
                actor character varying(200) NOT NULL,
                action character varying(64) NOT NULL,
                entity_type character varying(64) NOT NULL,
                entity_id uuid NOT NULL,
                before text NULL,
                after text NULL,
                correlation_id text NOT NULL,
                previous_hash character varying(64) NOT NULL,
                hash character varying(64) NOT NULL
            );

            CREATE INDEX IF NOT EXISTS ix_audit_entries_entity ON audit_entries (entity_type, entity_id, id);

            CREATE TABLE IF NOT EXISTS idempotency_keys (
                id uuid PRIMARY KEY,
                scope character varying(64) NOT NULL,
                key character varying(200) NOT NULL,
                request_hash character varying(64) NOT NULL,
                status_code integer NOT NULL,
                response_body text NOT NULL,
                content_type character varying(200) NULL,
                location character varying(512) NULL,
                etag character varying(64) NULL,
                created_at timestamptz NOT NULL
            );

            CREATE UNIQUE INDEX IF NOT EXISTS ix_idempotency_keys_scope_key ON idempotency_keys (scope, key);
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
                throw new InvalidOperationException("Brak connection stringa cv-write.");
            }

            return connectionString;
        }
    }
}