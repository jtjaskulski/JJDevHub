using News.Application.Ports;

using Npgsql;

using NpgsqlTypes;

namespace News.Infrastructure.Persistence
{
    public sealed class PostgresOutboxReader(string connectionString) : IOutboxReader
    {
        private const string SelectSql =
            """
            SELECT id, message_id, topic, key, type, schema_version, payload::text, correlation_id, stream_version
            FROM outbox_messages
            WHERE published_at IS NULL
            ORDER BY id
            LIMIT 100
            FOR UPDATE SKIP LOCKED
            """;

        public async Task<IOutboxBatch> LockUnpublishedAsync(CancellationToken cancellationToken)
        {
            var connection = new NpgsqlConnection(Required());
            await connection.OpenAsync(cancellationToken);
            NpgsqlTransaction? transaction = null;
            bool handed = false;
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
                handed = true;
                return batch;
            }
            finally
            {
                if (!handed)
                {
                    if (transaction is not null)
                    {
                        await transaction.DisposeAsync();
                    }

                    await connection.DisposeAsync();
                }
            }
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
                reader.GetInt32(8));
        }

        private string Required()
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Brak connection stringa news-write.");
            }

            return connectionString;
        }
    }
}