using System.Security.Cryptography;
using System.Text;

using News.Application;
using News.Application.Ports;

using Npgsql;

using NpgsqlTypes;

namespace News.Infrastructure.Persistence
{
    public sealed class NpgsqlIdempotencyStore(NewsWrite write, TimeProvider clock) : IIdempotencyStore
    {
        private const string DeleteSql =
            """
            DELETE FROM idempotency_keys
            WHERE created_at < @cutoff
            """;

        private const string ReadSql =
            """
            SELECT status_code, response_body, content_type, location, etag, request_hash
            FROM idempotency_keys
            WHERE scope = @scope AND key = @key
            """;

        private const string InsertSql =
            """
            INSERT INTO idempotency_keys (
                id, scope, key, request_hash, status_code, response_body, content_type, location, etag, created_at)
            VALUES (
                @id, @scope, @key, @request_hash, @status_code, @response_body, @content_type, @location, @etag, @created_at)
            """;

        public async Task<IIdempotencyLock> AcquireAsync(string scope, string key, CancellationToken cancellationToken)
        {
            NpgsqlConnection connection = await write.ConnectionAsync(cancellationToken);
            long id = LockId(scope, key);
            await ExecuteLockAsync(connection, "SELECT pg_advisory_lock(@id)", id, cancellationToken);
            await DeleteOldAsync(connection, cancellationToken);
            IdempotencyEntry? existing = await ReadAsync(connection, scope, key, cancellationToken);
            return new Lock(write, connection, clock, id, scope, key, existing);
        }

        private static long LockId(string scope, string key)
        {
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(scope + "\n" + key));
            return BitConverter.ToInt64(hash, 0);
        }

        private async Task DeleteOldAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
        {
            await using var command = new NpgsqlCommand(DeleteSql, connection);
            command.Parameters.Add(new NpgsqlParameter("cutoff", NpgsqlDbType.TimestampTz)
            {
                Value = clock.GetUtcNow().AddHours(-24),
            });
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        private static async Task<IdempotencyEntry?> ReadAsync(
            NpgsqlConnection connection,
            string scope,
            string key,
            CancellationToken cancellationToken)
        {
            await using var command = new NpgsqlCommand(ReadSql, connection);
            command.Parameters.Add(new NpgsqlParameter("scope", scope));
            command.Parameters.Add(new NpgsqlParameter("key", key));
            await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return new IdempotencyEntry(
                reader.GetInt32(0),
                reader.GetString(1),
                Optional(reader, 2),
                Optional(reader, 3),
                Optional(reader, 4),
                reader.GetString(5));
        }

        private static string? Optional(NpgsqlDataReader reader, int ordinal)
        {
            if (reader.IsDBNull(ordinal))
            {
                return null;
            }

            return reader.GetString(ordinal);
        }

        private static async Task ExecuteLockAsync(
            NpgsqlConnection connection,
            string sql,
            long id,
            CancellationToken cancellationToken)
        {
            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.Add(new NpgsqlParameter("id", id));
            await command.ExecuteScalarAsync(cancellationToken);
        }

        private sealed class Lock : IIdempotencyLock
        {
            private readonly NewsWrite _write;
            private readonly NpgsqlConnection _connection;
            private readonly TimeProvider _clock;
            private readonly long _id;
            private readonly string _scope;
            private readonly string _key;

            public Lock(
                NewsWrite write,
                NpgsqlConnection connection,
                TimeProvider clock,
                long id,
                string scope,
                string key,
                IdempotencyEntry? existing)
            {
                _write = write;
                _connection = connection;
                _clock = clock;
                _id = id;
                _scope = scope;
                _key = key;
                Existing = existing;
            }

            public IdempotencyEntry? Existing { get; }

            public async Task SaveAsync(IdempotencyEntry entry, CancellationToken cancellationToken)
            {
                NpgsqlTransaction transaction = await _write.BeginFollowUpAsync(cancellationToken);
                try
                {
                    await using var command = new NpgsqlCommand(InsertSql, _connection, transaction);
                    command.Parameters.Add(new NpgsqlParameter("id", Guid.CreateVersion7()));
                    command.Parameters.Add(new NpgsqlParameter("scope", _scope));
                    command.Parameters.Add(new NpgsqlParameter("key", _key));
                    command.Parameters.Add(new NpgsqlParameter("request_hash", entry.RequestHash));
                    command.Parameters.Add(new NpgsqlParameter("status_code", entry.StatusCode));
                    command.Parameters.Add(new NpgsqlParameter("response_body", entry.Body));
                    command.Parameters.Add(new NpgsqlParameter("content_type", Text(entry.ContentType)));
                    command.Parameters.Add(new NpgsqlParameter("location", Text(entry.Location)));
                    command.Parameters.Add(new NpgsqlParameter("etag", Text(entry.ETag)));
                    command.Parameters.Add(new NpgsqlParameter("created_at", NpgsqlDbType.TimestampTz) { Value = _clock.GetUtcNow() });
                    await command.ExecuteNonQueryAsync(cancellationToken);
                    await transaction.CommitAsync(cancellationToken);
                }
                finally
                {
                    await transaction.DisposeAsync();
                }
            }

            public Task CompleteAsync(CancellationToken cancellationToken)
            {
                return Task.CompletedTask;
            }

            public async ValueTask DisposeAsync()
            {
                await ExecuteLockAsync(_connection, "SELECT pg_advisory_unlock(@id)", _id, CancellationToken.None);
            }

            private static object Text(string? value)
            {
                if (value is null)
                {
                    return DBNull.Value;
                }

                return value;
            }
        }
    }
}