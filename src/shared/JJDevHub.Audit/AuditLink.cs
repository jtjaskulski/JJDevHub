namespace JJDevHub.Audit
{
    public sealed record AuditLink(
        long Id,
        DateTimeOffset OccurredAt,
        string Actor,
        string Action,
        string EntityType,
        Guid EntityId,
        string? Before,
        string? After,
        string CorrelationId,
        string PreviousHash,
        string Hash);
}