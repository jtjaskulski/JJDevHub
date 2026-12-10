namespace JJDevHub.Audit
{
    public sealed class AuditEntry
    {
        public AuditEntry(
            DateTimeOffset occurredAt,
            string actor,
            string action,
            string entityType,
            Guid entityId,
            string? before,
            string? after,
            string correlationId,
            string previousHash,
            string hash)
        {
            OccurredAt = occurredAt;
            Actor = actor;
            Action = action;
            EntityType = entityType;
            EntityId = entityId;
            Before = before;
            After = after;
            CorrelationId = correlationId;
            PreviousHash = previousHash;
            Hash = hash;
        }

        private AuditEntry()
        {
        }

        public long Id { get; private set; }

        public DateTimeOffset OccurredAt { get; private set; }

        public string Actor { get; private set; } = "";

        public string Action { get; private set; } = "";

        public string EntityType { get; private set; } = "";

        public Guid EntityId { get; private set; }

        public string? Before { get; private set; }

        public string? After { get; private set; }

        public string CorrelationId { get; private set; } = "";

        public string PreviousHash { get; private set; } = "";

        public string Hash { get; private set; } = "";

        public static AuditEntry Create(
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
            DateTimeOffset trimmed = AuditChain.Trim(occurredAt);
            string hash = AuditChain.Compute(
                trimmed,
                actor,
                action,
                entityType,
                entityId,
                before,
                after,
                correlationId,
                previousHash);
            return new AuditEntry(
                trimmed,
                actor,
                action,
                entityType,
                entityId,
                before,
                after,
                correlationId,
                previousHash,
                hash);
        }

        public AuditLink ToLink()
        {
            return new AuditLink(
                Id,
                OccurredAt,
                Actor,
                Action,
                EntityType,
                EntityId,
                Before,
                After,
                CorrelationId,
                PreviousHash,
                Hash);
        }
    }
}