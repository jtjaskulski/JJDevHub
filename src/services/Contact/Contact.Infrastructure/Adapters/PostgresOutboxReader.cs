using Contact.Application.Ports;

using Npgsql;

using NpgsqlTypes;

namespace Contact.Infrastructure.Adapters
{
    public sealed class PostgresOutboxReader(string connectionString) : IOutboxReader
    {
        private readonly string _connectionString = Required(connectionString);

        public async Task DeletePublishedBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(
                "DELETE FROM outbox_messages WHERE published_at IS NOT NULL AND published_at < @cutoff",
                connection);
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
                await using (var command = new NpgsqlCommand(
                    """
                    SELECT id, message_id, topic, key, type, schema_version, payload, correlation_id, trace_parent
                    FROM outbox_messages
                    WHERE published_at IS NULL
                    ORDER BY id
                    LIMIT 100
                    FOR UPDATE SKIP LOCKED
                    """,
                    connection,
                    transaction))
                {
                    await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
                    while (await reader.ReadAsync(cancellationToken))
                    {
                        rows.Add(Read(reader));
                    }
                }

                var batch = new LockedBatch(connection, transaction, rows);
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
                throw new InvalidOperationException("Brak connection stringa contact-write.");
            }

            return value;
        }

        private static OutboxDelivery Read(NpgsqlDataReader reader)
        {
            return new OutboxDelivery(
                reader.GetInt64(0),
                reader.GetGuid(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetInt32(5),
                reader.GetString(6),
                reader.IsDBNull(7) ? null : reader.GetString(7),
                reader.IsDBNull(8) ? null : reader.GetString(8));
        }

        private sealed class LockedBatch(NpgsqlConnection connection, NpgsqlTransaction transaction, IReadOnlyList<OutboxDelivery> rows)
            : IOutboxBatch
        {
            private bool _finished;

            public IReadOnlyList<OutboxDelivery> Rows { get; } = rows;

            public async Task MarkPublishedAsync(DateTimeOffset publishedAt, CancellationToken cancellationToken)
            {
                await using var command = new NpgsqlCommand(
                    "UPDATE outbox_messages SET published_at = @published_at WHERE id = ANY(@ids)",
                    connection,
                    transaction);
                command.Parameters.Add(new NpgsqlParameter("published_at", NpgsqlDbType.TimestampTz) { Value = publishedAt });
                command.Parameters.Add(Ids());
                await command.ExecuteNonQueryAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                _finished = true;
            }

            public async Task RecordFailureAsync(string error, CancellationToken cancellationToken)
            {
                if (!_finished)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    _finished = true;
                }

                await using var command = new NpgsqlCommand(
                    "UPDATE outbox_messages SET attempts = attempts + 1, last_error = @last_error WHERE id = ANY(@ids)",
                    connection);
                command.Parameters.Add(Ids());
                command.Parameters.Add(new NpgsqlParameter("last_error", NpgsqlDbType.Text) { Value = error });
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            public async ValueTask DisposeAsync()
            {
                if (!_finished)
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                    _finished = true;
                }

                await transaction.DisposeAsync();
                await connection.DisposeAsync();
            }

            private NpgsqlParameter Ids()
            {
                var ids = new long[Rows.Count];
                for (int index = 0; index < Rows.Count; index++)
                {
                    ids[index] = Rows[index].Id;
                }

                return new NpgsqlParameter<long[]>("ids", ids);
            }
        }
    }
}