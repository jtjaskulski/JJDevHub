using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace JJDevHub.Audit
{
    public static class AuditChain
    {
        public const string Genesis = "0000000000000000000000000000000000000000000000000000000000000000";

        public const string AppendOnlyMessage = "audit is append-only";

        public static DateTimeOffset Trim(DateTimeOffset occurredAt)
        {
            DateTimeOffset utc = occurredAt.ToUniversalTime();
            long ticks = utc.UtcDateTime.Ticks;
            long trimmed = ticks - (ticks % 10);
            return new DateTimeOffset(trimmed, TimeSpan.Zero);
        }

        public static string Canonical(
            DateTimeOffset occurredAt,
            string actor,
            string action,
            string entityType,
            Guid entityId,
            string? before,
            string? after,
            string correlationId,
            string previousHash)
        {
            string occurred = Trim(occurredAt).ToString("yyyy-MM-dd'T'HH:mm:ss.ffffff'Z'", CultureInfo.InvariantCulture);
            return string.Join(
                '\n',
                occurred,
                actor,
                action,
                entityType,
                entityId.ToString("D"),
                before ?? "",
                after ?? "",
                correlationId,
                previousHash);
        }

        public static string Compute(
            DateTimeOffset occurredAt,
            string actor,
            string action,
            string entityType,
            Guid entityId,
            string? before,
            string? after,
            string correlationId,
            string previousHash)
        {
            string canonical = Canonical(
                occurredAt,
                actor,
                action,
                entityType,
                entityId,
                before,
                after,
                correlationId,
                previousHash);
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(canonical));
            return Convert.ToHexStringLower(hash);
        }

        public static AuditVerification Verify(IReadOnlyList<AuditLink> entries)
        {
            var last = new Dictionary<(string EntityType, Guid EntityId), string>();
            long? broken = null;
            foreach (AuditLink entry in entries.OrderBy(item => item.Id))
            {
                if (broken is null && !Matches(entry, last))
                {
                    broken = entry.Id;
                }

                last[(entry.EntityType, entry.EntityId)] = entry.Hash;
            }

            return new AuditVerification(broken is null, entries.Count, broken);
        }

        private static bool Matches(
            AuditLink entry,
            Dictionary<(string EntityType, Guid EntityId), string> last)
        {
            string expected = last.TryGetValue((entry.EntityType, entry.EntityId), out string? previous)
                ? previous
                : Genesis;
            if (entry.PreviousHash != expected)
            {
                return false;
            }

            string computed = Compute(
                entry.OccurredAt,
                entry.Actor,
                entry.Action,
                entry.EntityType,
                entry.EntityId,
                entry.Before,
                entry.After,
                entry.CorrelationId,
                entry.PreviousHash);
            return entry.Hash == computed;
        }
    }
}