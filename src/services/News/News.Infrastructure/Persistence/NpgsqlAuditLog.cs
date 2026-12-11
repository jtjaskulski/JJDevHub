using JJDevHub.Audit;

using Npgsql;

using NpgsqlTypes;

namespace News.Infrastructure.Persistence
{
    public sealed class NpgsqlAuditLog(NewsWrite write) : IAuditLog
    {
        private const string PreviousSql =
            """
            SELECT hash
            FROM audit_entries
            WHERE entity_type = @entity_type AND entity_id = @entity_id
            ORDER BY id DESC
            LIMIT 1
            """;

        private const string InsertSql =
            """
            INSERT INTO audit_entries (
                occurred_at, actor, action, entity_type, entity_id, before, after, correlation_id, previous_hash, hash)
            VALUES (
                @occurred_at, @actor, @action, @entity_type, @entity_id, @before, @after, @correlation_id, @previous_hash, @hash)
            """;

        public async Task AppendAsync(AuditDraft draft, CancellationToken cancellationToken)
        {
            NpgsqlTransaction transaction = await write.TransactionAsync(cancellationToken);
            NpgsqlConnection connection = await write.ConnectionAsync(cancellationToken);
            string previous = await PreviousHashAsync(connection, transaction, draft, cancellationToken);
            AuditEntry entry = AuditEntry.Create(
                draft.OccurredAt,
                draft.Actor,
                draft.Action,
                draft.EntityType,
                draft.EntityId,
                draft.Before,
                draft.After,
                draft.CorrelationId,
                previous);
            await using var command = new NpgsqlCommand(InsertSql, connection, transaction);
            command.Parameters.Add(new NpgsqlParameter("occurred_at", NpgsqlDbType.TimestampTz) { Value = entry.OccurredAt });
            command.Parameters.Add(new NpgsqlParameter("actor", entry.Actor));
            command.Parameters.Add(new NpgsqlParameter("action", entry.Action));
            command.Parameters.Add(new NpgsqlParameter("entity_type", entry.EntityType));
            command.Parameters.Add(new NpgsqlParameter("entity_id", entry.EntityId));
            command.Parameters.Add(new NpgsqlParameter("before", Text(entry.Before)));
            command.Parameters.Add(new NpgsqlParameter("after", Text(entry.After)));
            command.Parameters.Add(new NpgsqlParameter("correlation_id", entry.CorrelationId));
            command.Parameters.Add(new NpgsqlParameter("previous_hash", entry.PreviousHash));
            command.Parameters.Add(new NpgsqlParameter("hash", entry.Hash));
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        public Task<IReadOnlyList<AuditEntry>> ListAsync(CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Lista audytu notatki nie jest w tym numerze.");
        }

        public Task<AuditVerification> VerifyAsync(CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Weryfikacja audytu notatki nie jest w tym numerze.");
        }

        private static async Task<string> PreviousHashAsync(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            AuditDraft draft,
            CancellationToken cancellationToken)
        {
            await using var command = new NpgsqlCommand(PreviousSql, connection, transaction);
            command.Parameters.Add(new NpgsqlParameter("entity_type", draft.EntityType));
            command.Parameters.Add(new NpgsqlParameter("entity_id", draft.EntityId));
            object? value = await command.ExecuteScalarAsync(cancellationToken);
            if (value is string hash)
            {
                return hash;
            }

            return AuditChain.Genesis;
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