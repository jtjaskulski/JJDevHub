using Npgsql;

namespace Cv.Infrastructure.Read
{
    public static class TechnologyCopyStore
    {
        private const string InboxSql =
            """
            INSERT INTO inbox_messages (consumer, message_id)
            VALUES (@consumer, @message_id)
            """;

        private const string UpsertSql =
            """
            INSERT INTO technology_copy (slug, name_pl, name_en, deleted, state_version)
            VALUES (@slug, @name_pl, @name_en, @deleted, @state_version)
            ON CONFLICT (slug) DO UPDATE
            SET name_pl = EXCLUDED.name_pl,
                name_en = EXCLUDED.name_en,
                deleted = EXCLUDED.deleted,
                state_version = EXCLUDED.state_version
            WHERE technology_copy.state_version <= EXCLUDED.state_version
            """;

        public static async Task SaveAsync(
            string connectionString,
            Guid messageId,
            TechnologyCopy? copy,
            CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(Required(connectionString));
            await connection.OpenAsync(cancellationToken);
            await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync(cancellationToken);
            if (!await RememberAsync(connection, transaction, messageId, cancellationToken))
            {
                await transaction.RollbackAsync(cancellationToken);
                return;
            }

            if (copy is not null)
            {
                await UpsertAsync(connection, transaction, copy, cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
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
                command.Parameters.Add(new NpgsqlParameter("consumer", CvReadSchema.ConsumerName));
                command.Parameters.Add(new NpgsqlParameter("message_id", messageId));
                await command.ExecuteNonQueryAsync(cancellationToken);
                return true;
            }
            catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return false;
            }
        }

        private static async Task UpsertAsync(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            TechnologyCopy copy,
            CancellationToken cancellationToken)
        {
            await using var command = new NpgsqlCommand(UpsertSql, connection, transaction);
            command.Parameters.Add(new NpgsqlParameter("slug", copy.Slug));
            command.Parameters.Add(new NpgsqlParameter("name_pl", copy.NamePl));
            command.Parameters.Add(new NpgsqlParameter("name_en", copy.NameEn));
            command.Parameters.Add(new NpgsqlParameter("deleted", copy.Deleted));
            command.Parameters.Add(new NpgsqlParameter("state_version", copy.StateVersion));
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