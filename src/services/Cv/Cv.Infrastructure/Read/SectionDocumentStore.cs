using Npgsql;

using NpgsqlTypes;

namespace Cv.Infrastructure.Read
{
    public static class SectionDocumentStore
    {
        private const string InboxSql =
            """
            INSERT INTO inbox_messages (consumer, message_id)
            VALUES (@consumer, @message_id)
            """;

        private const string FindSql =
            """
            SELECT payload::text, hidden, removed, version
            FROM section_document
            WHERE kind = @kind AND id = @id
            """;

        private const string UpsertSql =
            """
            INSERT INTO section_document (kind, id, payload, hidden, removed, version)
            VALUES (@kind, @id, @payload, @hidden, @removed, @version)
            ON CONFLICT (kind, id) DO UPDATE
            SET payload = EXCLUDED.payload,
                hidden = EXCLUDED.hidden,
                removed = EXCLUDED.removed,
                version = EXCLUDED.version
            WHERE section_document.version < EXCLUDED.version
            """;

        public static async Task<bool> SaveAsync(
            string connectionString,
            Guid messageId,
            string key,
            string type,
            string payload,
            int streamVersion,
            CancellationToken cancellationToken)
        {
            if (!SectionFold.TryKind(type, out string kind) || streamVersion < 1 || !Guid.TryParse(key, out Guid id) || id == Guid.Empty)
            {
                return false;
            }

            await using var connection = new NpgsqlConnection(Required(connectionString));
            await connection.OpenAsync(cancellationToken);
            await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync(cancellationToken);
            if (!await RememberAsync(connection, transaction, messageId, cancellationToken))
            {
                await transaction.RollbackAsync(cancellationToken);
                return true;
            }

            SectionDocument? current = await FindAsync(connection, transaction, kind, id, cancellationToken);
            SectionDecision decision = SectionFold.Apply(current, key, type, payload, streamVersion);
            if (!decision.Accepted)
            {
                await transaction.RollbackAsync(cancellationToken);
                return false;
            }

            if (decision.Document is not null)
            {
                await UpsertAsync(connection, transaction, decision.Document, cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            return true;
        }

        private static async Task<bool> RememberAsync(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            Guid messageId,
            CancellationToken cancellationToken)
        {
            try
            {
                await using var command = new NpgsqlCommand(InboxSql, connection, transaction);
                command.Parameters.Add(new NpgsqlParameter("consumer", CvReadSchema.SectionConsumerName));
                command.Parameters.Add(new NpgsqlParameter("message_id", messageId));
                await command.ExecuteNonQueryAsync(cancellationToken);
                return true;
            }
            catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return false;
            }
        }

        private static async Task<SectionDocument?> FindAsync(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            string kind,
            Guid id,
            CancellationToken cancellationToken)
        {
            await using var command = new NpgsqlCommand(FindSql, connection, transaction);
            command.Parameters.Add(new NpgsqlParameter("kind", kind));
            command.Parameters.Add(new NpgsqlParameter("id", id));
            await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return new SectionDocument(
                kind,
                id,
                SectionFold.Read(reader.GetString(0)),
                reader.GetBoolean(1),
                reader.GetBoolean(2),
                reader.GetInt32(3));
        }

        private static async Task UpsertAsync(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            SectionDocument document,
            CancellationToken cancellationToken)
        {
            await using var command = new NpgsqlCommand(UpsertSql, connection, transaction);
            command.Parameters.Add(new NpgsqlParameter("kind", document.Kind));
            command.Parameters.Add(new NpgsqlParameter("id", document.Id));
            command.Parameters.Add(new NpgsqlParameter("payload", NpgsqlDbType.Jsonb) { Value = SectionFold.Serialize(document.Body) });
            command.Parameters.Add(new NpgsqlParameter("hidden", document.Hidden));
            command.Parameters.Add(new NpgsqlParameter("removed", document.Removed));
            command.Parameters.Add(new NpgsqlParameter("version", document.Version));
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