using Identity.Application.Ports;

using Npgsql;

using NpgsqlTypes;

namespace Identity.Infrastructure.Adapters
{
    public sealed class PostgresOutboxReader(string connectionString) : IOutboxReader
    {
        private const string SelectSql =
            """
            SELECT id, message_id, topic, key, type, schema_version, payload, correlation_id, trace_parent
            FROM outbox_messages
            WHERE published_at IS NULL
            ORDER BY id
            LIMIT 100
            FOR UPDATE SKIP LOCKED
            """;

        private const string DeleteSql =
            """
            DELETE FROM outbox_messages
            WHERE published_at IS NOT NULL
              AND published_at < @cutoff
            """;

        private readonly string _connectionString = Required(connectionString);

        public async Task DeletePublishedBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(DeleteSql, connection);
            command.Parameters.Add(new NpgsqlParameter("cutoff", NpgsqlDbType.TimestampTz) { Value = cutoff });
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        public async Task<IOutboxBatch> LockUnpublishedAsync(CancellationToken cancellationToken)
        {
            var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);
            NpgsqlTransaction? transaction = null;
            try
            {
                transaction = await connection.BeginTransactionAsync(cancellationToken);
                var rows = new List<OutboxDelivery>();
                await using (var command = new NpgsqlCommand(SelectSql, connection, transaction))
                {
                    await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
                    while (await reader.ReadAsync(cancellationToken))
                    {
                        rows.Add(Read(reader));
                    }
                }

                IOutboxBatch batch = new PostgresOutboxBatch(connection, transaction, rows);
                transaction = null;
                return batch;
            }
            catch
            {
                if (transaction is not null)
                {
                    await transaction.DisposeAsync();
                }

                await connection.DisposeAsync();
                throw;
            }
        }

        private static string Required(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException("Brak connection stringa identity-write.");
            }

            return value;
        }

        private static OutboxDelivery Read(NpgsqlDataReader reader)
        {
            return new OutboxDelivery(
                reader.GetInt64(reader.GetOrdinal("id")),
                reader.GetGuid(reader.GetOrdinal("message_id")),
                reader.GetString(reader.GetOrdinal("topic")),
                reader.GetString(reader.GetOrdinal("key")),
                reader.GetString(reader.GetOrdinal("type")),
                reader.GetInt32(reader.GetOrdinal("schema_version")),
                reader.GetString(reader.GetOrdinal("payload")),
                ReadOptional(reader, "correlation_id"),
                ReadOptional(reader, "trace_parent"));
        }

        private static string? ReadOptional(NpgsqlDataReader reader, string name)
        {
            int ordinal = reader.GetOrdinal(name);
            if (reader.IsDBNull(ordinal))
            {
                return null;
            }

            return reader.GetString(ordinal);
        }
    }
}
