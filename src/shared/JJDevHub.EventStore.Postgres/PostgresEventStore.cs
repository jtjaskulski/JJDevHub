using System.Text;

using JJDevHub.EventStore;
using JJDevHub.Shared.Kernel;

using Npgsql;

using NpgsqlTypes;

namespace JJDevHub.EventStore.Postgres
{
    public sealed class PostgresEventStore(string connectionString) : IEventStore
    {
        private const string LockVersionSql =
            """
            SELECT version
            FROM stream_events
            WHERE stream_id = @stream_id
            ORDER BY version DESC
            LIMIT 1
            FOR UPDATE
            """;

        private const string InsertSql =
            """
            INSERT INTO stream_events (stream_id, version, type, payload, occurred_at)
            VALUES (@stream_id, @version, @type, @payload, @occurred_at)
            """;

        private const string ReadSql =
            """
            SELECT version, type, payload::text, occurred_at
            FROM stream_events
            WHERE stream_id = @stream_id
            ORDER BY version ASC
            """;

        private const string ReadAfterSql =
            """
            SELECT stream_id, version, position, type, payload::text, occurred_at
            FROM stream_events
            WHERE position > @position
            ORDER BY position ASC
            """;

        public Task<Result> Append(
            StreamKey streamId,
            int expectedVersion,
            IReadOnlyList<NewEvent> events,
            CancellationToken cancellationToken)
        {
            return AppendOwned(streamId, expectedVersion, events, cancellationToken);
        }

        public async Task<Result> Append(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            StreamKey streamId,
            int expectedVersion,
            IReadOnlyList<NewEvent> events,
            CancellationToken cancellationToken)
        {
            Result? rejected = StreamGuard.Reject(streamId, events);
            if (rejected is Result failure)
            {
                return failure;
            }

            try
            {
                return await WriteAsync(connection, transaction, streamId, expectedVersion, events, cancellationToken);
            }
            catch (PostgresException exception) when (IsVersionConflict(exception))
            {
                return StreamGuard.VersionConflict();
            }
        }

        public Task<Result<IReadOnlyList<StreamEvent>>> Read(
            StreamKey streamId,
            CancellationToken cancellationToken)
        {
            return ReadOwned(streamId, cancellationToken);
        }

        public async Task<Result<IReadOnlyList<StreamEvent>>> Read(
            NpgsqlConnection connection,
            NpgsqlTransaction? transaction,
            StreamKey streamId,
            CancellationToken cancellationToken)
        {
            Result? rejected = StreamGuard.RejectKey(streamId);
            if (rejected is Result failure)
            {
                return Result<IReadOnlyList<StreamEvent>>.Fail(failure.Error);
            }

            await using var command = new NpgsqlCommand(ReadSql, connection, transaction);
            command.Parameters.Add(new NpgsqlParameter("stream_id", streamId.Value));
            return Result<IReadOnlyList<StreamEvent>>.Ok(await ReadStreamAsync(command, cancellationToken));
        }

        public Task<Result<IReadOnlyList<StoredEvent>>> ReadAfter(
            long position,
            CancellationToken cancellationToken)
        {
            return ReadAfterOwned(position, cancellationToken);
        }

        public async Task<Result<IReadOnlyList<StoredEvent>>> ReadAfter(
            NpgsqlConnection connection,
            NpgsqlTransaction? transaction,
            long position,
            CancellationToken cancellationToken)
        {
            await using var command = new NpgsqlCommand(ReadAfterSql, connection, transaction);
            command.Parameters.Add(new NpgsqlParameter("position", position));
            return Result<IReadOnlyList<StoredEvent>>.Ok(await ReadStoredAsync(command, cancellationToken));
        }

        private async Task<Result> AppendOwned(
            StreamKey streamId,
            int expectedVersion,
            IReadOnlyList<NewEvent> events,
            CancellationToken cancellationToken)
        {
            Result? rejected = StreamGuard.Reject(streamId, events);
            if (rejected is Result failure)
            {
                return failure;
            }

            await using var connection = new NpgsqlConnection(Required());
            await connection.OpenAsync(cancellationToken);
            await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync(cancellationToken);
            Result written = await Append(connection, transaction, streamId, expectedVersion, events, cancellationToken);
            if (!written.IsSuccess)
            {
                await transaction.RollbackAsync(cancellationToken);
                return written;
            }

            await transaction.CommitAsync(cancellationToken);
            return written;
        }

        private async Task<Result<IReadOnlyList<StreamEvent>>> ReadOwned(
            StreamKey streamId,
            CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(Required());
            await connection.OpenAsync(cancellationToken);
            return await Read(connection, null, streamId, cancellationToken);
        }

        private async Task<Result<IReadOnlyList<StoredEvent>>> ReadAfterOwned(
            long position,
            CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(Required());
            await connection.OpenAsync(cancellationToken);
            return await ReadAfter(connection, null, position, cancellationToken);
        }

        private static async Task<Result> WriteAsync(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            StreamKey streamId,
            int expectedVersion,
            IReadOnlyList<NewEvent> events,
            CancellationToken cancellationToken)
        {
            int current = await CurrentVersionAsync(connection, transaction, streamId.Value, cancellationToken);
            if (current != expectedVersion)
            {
                return StreamGuard.VersionConflict();
            }

            for (int index = 0; index < events.Count; index++)
            {
                int version = StreamGuard.VersionFor(expectedVersion, index);
                await InsertAsync(connection, transaction, streamId.Value, version, events[index], cancellationToken);
            }

            return Result.Ok();
        }

        private static async Task<int> CurrentVersionAsync(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            string streamId,
            CancellationToken cancellationToken)
        {
            await using var command = new NpgsqlCommand(LockVersionSql, connection, transaction);
            command.Parameters.Add(new NpgsqlParameter("stream_id", streamId));
            object? value = await command.ExecuteScalarAsync(cancellationToken);
            if (value is null || value is DBNull)
            {
                return 0;
            }

            return (int)value;
        }

        private static async Task InsertAsync(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            string streamId,
            int version,
            NewEvent item,
            CancellationToken cancellationToken)
        {
            await using var command = new NpgsqlCommand(InsertSql, connection, transaction);
            command.Parameters.Add(new NpgsqlParameter("stream_id", streamId));
            command.Parameters.Add(new NpgsqlParameter("version", version));
            command.Parameters.Add(new NpgsqlParameter("type", item.Type));
            command.Parameters.Add(JsonPayload(item));
            command.Parameters.Add(new NpgsqlParameter("occurred_at", NpgsqlDbType.TimestampTz) { Value = item.OccurredAt });
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        private static async Task<IReadOnlyList<StreamEvent>> ReadStreamAsync(
            NpgsqlCommand command,
            CancellationToken cancellationToken)
        {
            var events = new List<StreamEvent>();
            await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                events.Add(new StreamEvent(
                    reader.GetString(1),
                    reader.GetInt32(0),
                    Encoding.UTF8.GetBytes(reader.GetString(2)),
                    ReadTime(reader, 3)));
            }

            return events;
        }

        private static async Task<IReadOnlyList<StoredEvent>> ReadStoredAsync(
            NpgsqlCommand command,
            CancellationToken cancellationToken)
        {
            var events = new List<StoredEvent>();
            await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                events.Add(new StoredEvent(
                    reader.GetString(0),
                    reader.GetString(3),
                    reader.GetInt32(1),
                    reader.GetInt64(2),
                    Encoding.UTF8.GetBytes(reader.GetString(4)),
                    ReadTime(reader, 5)));
            }

            return events;
        }

        private static NpgsqlParameter JsonPayload(NewEvent item)
        {
            return new NpgsqlParameter("payload", NpgsqlDbType.Jsonb)
            {
                Value = Encoding.UTF8.GetString(item.Payload.Span),
            };
        }

        private static DateTimeOffset ReadTime(NpgsqlDataReader reader, int ordinal)
        {
            return reader.GetFieldValue<DateTimeOffset>(ordinal);
        }

        private static bool IsVersionConflict(PostgresException exception)
        {
            return exception.SqlState == PostgresErrorCodes.UniqueViolation
                && exception.ConstraintName == "stream_events_pkey";
        }

        private string Required()
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Brak connection stringa strumienia.");
            }

            return connectionString;
        }
    }
}