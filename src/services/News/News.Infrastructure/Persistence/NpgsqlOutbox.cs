using News.Application.Ports;

using Npgsql;

using NpgsqlTypes;

namespace News.Infrastructure.Persistence
{
    public sealed class NpgsqlOutbox(NewsWrite write) : IOutbox
    {
        private const string Sql =
            """
            INSERT INTO outbox_messages (
                message_id, topic, key, type, schema_version, payload, correlation_id, trace_parent,
                occurred_at, attempts, stream_version)
            VALUES (
                @message_id, @topic, @key, @type, @schema_version, @payload, @correlation_id, NULL,
                @occurred_at, 0, @stream_version)
            """;

        public async Task EnqueueAsync(OutboxMessage message, CancellationToken cancellationToken)
        {
            NpgsqlTransaction transaction = await write.TransactionAsync(cancellationToken);
            await using var command = new NpgsqlCommand(Sql, await write.ConnectionAsync(cancellationToken), transaction);
            command.Parameters.Add(new NpgsqlParameter("message_id", message.MessageId));
            command.Parameters.Add(new NpgsqlParameter("topic", message.Topic));
            command.Parameters.Add(new NpgsqlParameter("key", message.Key));
            command.Parameters.Add(new NpgsqlParameter("type", message.Type));
            command.Parameters.Add(new NpgsqlParameter("schema_version", message.SchemaVersion));
            command.Parameters.Add(new NpgsqlParameter("payload", NpgsqlDbType.Jsonb) { Value = message.Payload });
            command.Parameters.Add(new NpgsqlParameter("correlation_id", SqlText(message.CorrelationId)));
            command.Parameters.Add(new NpgsqlParameter("occurred_at", NpgsqlDbType.TimestampTz) { Value = message.OccurredAt });
            command.Parameters.Add(new NpgsqlParameter("stream_version", message.StreamVersion));
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        private static object SqlText(string? value)
        {
            if (value is null)
            {
                return DBNull.Value;
            }

            return value;
        }
    }
}