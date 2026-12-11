using Npgsql;

using NpgsqlTypes;

namespace Learning.Relay.Tests
{
    internal static class OutboxRows
    {
        internal static async Task ResetAsync(string connectionString, CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand("DELETE FROM outbox_messages", connection);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        internal static async Task InsertAsync(
            string connectionString,
            Guid messageId,
            string topic,
            string key,
            string payload,
            string? correlationId,
            string? traceParent,
            DateTimeOffset? publishedAt,
            DateTimeOffset occurredAt,
            CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(
                """
                INSERT INTO outbox_messages (
                    message_id, topic, key, type, schema_version, payload,
                    correlation_id, trace_parent, occurred_at, published_at, attempts)
                VALUES (
                    @message_id, @topic, @key, @type, @schema_version, @payload,
                    @correlation_id, @trace_parent, @occurred_at, @published_at, 0)
                """,
                connection);
            command.Parameters.AddWithValue("message_id", messageId);
            command.Parameters.AddWithValue("topic", topic);
            command.Parameters.AddWithValue("key", key);
            command.Parameters.AddWithValue("type", "learning.course-published.v1");
            command.Parameters.AddWithValue("schema_version", 1);
            command.Parameters.Add(new NpgsqlParameter("payload", NpgsqlDbType.Jsonb) { Value = payload });
            command.Parameters.Add(Optional("correlation_id", correlationId));
            command.Parameters.Add(Optional("trace_parent", traceParent));
            command.Parameters.Add(new NpgsqlParameter("occurred_at", NpgsqlDbType.TimestampTz) { Value = occurredAt });
            command.Parameters.Add(new NpgsqlParameter("published_at", NpgsqlDbType.TimestampTz)
            {
                Value = publishedAt.HasValue ? publishedAt.Value : DBNull.Value,
            });
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        internal static async Task<OutboxState> ReadAsync(
            string connectionString,
            Guid messageId,
            CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(
                """
                SELECT published_at, attempts, last_error
                FROM outbox_messages
                WHERE message_id = @message_id
                """,
                connection);
            command.Parameters.AddWithValue("message_id", messageId);
            await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                throw new InvalidOperationException("Brak wiersza.");
            }

            DateTimeOffset? publishedAt = reader.IsDBNull(0) ? null : reader.GetFieldValue<DateTimeOffset>(0);
            int attempts = reader.GetInt32(1);
            string? error = reader.IsDBNull(2) ? null : reader.GetString(2);
            return new OutboxState(publishedAt, attempts, error);
        }

        internal static async Task<bool> ExistsAsync(
            string connectionString,
            Guid messageId,
            CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(
                "SELECT COUNT(*) FROM outbox_messages WHERE message_id = @message_id",
                connection);
            command.Parameters.AddWithValue("message_id", messageId);
            object? scalar = await command.ExecuteScalarAsync(cancellationToken);
            return scalar is long count && count == 1;
        }

        internal static async Task<long> CountUnpublishedAsync(
            string connectionString,
            string key,
            CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(
                """
                SELECT COUNT(*)
                FROM outbox_messages
                WHERE published_at IS NULL AND key = @key
                """,
                connection);
            command.Parameters.AddWithValue("key", key);
            object? scalar = await command.ExecuteScalarAsync(cancellationToken);
            if (scalar is not long count)
            {
                throw new InvalidOperationException("Brak liczby wierszy.");
            }

            return count;
        }

        internal static async Task<HeldRow> LockAsync(
            string connectionString,
            Guid messageId,
            CancellationToken cancellationToken)
        {
            var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            NpgsqlTransaction transaction = await connection.BeginTransactionAsync(cancellationToken);
            try
            {
                await using var command = new NpgsqlCommand(
                    """
                    SELECT id
                    FROM outbox_messages
                    WHERE message_id = @message_id
                    FOR UPDATE
                    """,
                    connection,
                    transaction);
                command.Parameters.AddWithValue("message_id", messageId);
                object? scalar = await command.ExecuteScalarAsync(cancellationToken);
                if (scalar is not long)
                {
                    throw new InvalidOperationException("Nie zablokowano wiersza.");
                }

                return new HeldRow(connection, transaction);
            }
            catch
            {
                await transaction.DisposeAsync();
                await connection.DisposeAsync();
                throw;
            }
        }

        private static NpgsqlParameter Optional(string name, string? value)
        {
            return new NpgsqlParameter(name, NpgsqlDbType.Text)
            {
                Value = value is null ? DBNull.Value : value,
            };
        }
    }

    internal sealed record OutboxState(DateTimeOffset? PublishedAt, int Attempts, string? LastError);

    internal sealed class HeldRow(NpgsqlConnection connection, NpgsqlTransaction transaction) : IAsyncDisposable
    {
        public async Task CommitAsync(CancellationToken cancellationToken)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        public async ValueTask DisposeAsync()
        {
            await transaction.DisposeAsync();
            await connection.DisposeAsync();
        }
    }
}