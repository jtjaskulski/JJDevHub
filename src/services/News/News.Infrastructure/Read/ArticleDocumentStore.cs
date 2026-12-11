using System.Text.Json;

using JJDevHub.Shared.Kernel;

using News.Infrastructure.Persistence;

using Npgsql;

using NpgsqlTypes;

namespace News.Infrastructure.Read
{
    public static class ArticleDocumentStore
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        private const string InboxSql =
            """
            INSERT INTO inbox_messages (consumer, message_id)
            VALUES (@consumer, @message_id)
            """;

        private const string FindSql =
            """
            SELECT payload::text
            FROM article_document
            WHERE slug = @slug
            """;

        private const string UpsertSql =
            """
            INSERT INTO article_document (slug, payload, visibility, version, updated_at)
            VALUES (@slug, @payload, @visibility, @version, @updated_at)
            ON CONFLICT (slug) DO UPDATE
            SET payload = EXCLUDED.payload,
                visibility = EXCLUDED.visibility,
                version = EXCLUDED.version,
                updated_at = EXCLUDED.updated_at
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
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync(cancellationToken);
            if (!await RememberAsync(connection, transaction, messageId, cancellationToken))
            {
                await transaction.RollbackAsync(cancellationToken);
                return true;
            }

            ArticleState? current = await FindAsync(connection, transaction, key, cancellationToken);
            Result<ArticleState> folded = ArticleFold.Apply(current, key, type, payload, streamVersion);
            if (!folded.IsSuccess)
            {
                await transaction.RollbackAsync(cancellationToken);
                return false;
            }

            await UpsertAsync(connection, transaction, folded.Value, cancellationToken);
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
                command.Parameters.Add(new NpgsqlParameter("consumer", NewsReadSchema.ConsumerName));
                command.Parameters.Add(new NpgsqlParameter("message_id", messageId));
                await command.ExecuteNonQueryAsync(cancellationToken);
                return true;
            }
            catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return false;
            }
        }

        private static async Task<ArticleState?> FindAsync(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            string slug,
            CancellationToken cancellationToken)
        {
            await using var command = new NpgsqlCommand(FindSql, connection, transaction);
            command.Parameters.Add(new NpgsqlParameter("slug", slug));
            object? value = await command.ExecuteScalarAsync(cancellationToken);
            if (value is not string json)
            {
                return null;
            }

            return JsonSerializer.Deserialize<ArticleState>(json, Json);
        }

        private static async Task UpsertAsync(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            ArticleState state,
            CancellationToken cancellationToken)
        {
            await using var command = new NpgsqlCommand(UpsertSql, connection, transaction);
            command.Parameters.Add(new NpgsqlParameter("slug", state.Slug));
            command.Parameters.Add(new NpgsqlParameter("payload", NpgsqlDbType.Jsonb) { Value = ArticleFold.Serialize(state) });
            command.Parameters.Add(new NpgsqlParameter("visibility", state.Visibility));
            command.Parameters.Add(new NpgsqlParameter("version", state.Version));
            command.Parameters.Add(new NpgsqlParameter("updated_at", NpgsqlDbType.TimestampTz) { Value = state.OccurredAt });
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }
}