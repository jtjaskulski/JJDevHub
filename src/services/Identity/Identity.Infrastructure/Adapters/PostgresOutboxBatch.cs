using Identity.Application.Ports;

using Npgsql;

using NpgsqlTypes;

namespace Identity.Infrastructure.Adapters
{
    internal sealed class PostgresOutboxBatch(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        IReadOnlyList<OutboxDelivery> rows) : IOutboxBatch
    {
        private const string PublishedSql =
            """
            UPDATE outbox_messages
            SET published_at = @published_at
            WHERE id = ANY(@ids)
            """;

        private const string AttemptsSql =
            """
            UPDATE outbox_messages
            SET attempts = attempts + 1,
                last_error = @last_error
            WHERE id = ANY(@ids)
            """;

        private bool _committed;

        private bool _finished;

        public IReadOnlyList<OutboxDelivery> Rows { get; } = rows;

        public async Task MarkPublishedAsync(DateTimeOffset publishedAt, CancellationToken cancellationToken)
        {
            await using var command = new NpgsqlCommand(PublishedSql, connection, transaction);
            command.Parameters.Add(new NpgsqlParameter("published_at", NpgsqlDbType.TimestampTz) { Value = publishedAt });
            command.Parameters.Add(IdsParameter());
            await command.ExecuteNonQueryAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            _committed = true;
            _finished = true;
        }

        public async Task RecordFailureAsync(string error, CancellationToken cancellationToken)
        {
            if (_committed)
            {
                return;
            }

            if (!_finished)
            {
                await transaction.RollbackAsync(cancellationToken);
                _finished = true;
            }

            await using var command = new NpgsqlCommand(AttemptsSql, connection);
            command.Parameters.Add(IdsParameter());
            command.Parameters.Add(new NpgsqlParameter("last_error", NpgsqlDbType.Text) { Value = error });
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                if (!_finished)
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                    _finished = true;
                }
            }
            finally
            {
                await transaction.DisposeAsync();
                await connection.DisposeAsync();
            }
        }

        private NpgsqlParameter IdsParameter()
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
