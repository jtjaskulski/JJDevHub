namespace JJDevHub.Audit
{
    public sealed record AuditDraft(
        DateTimeOffset OccurredAt,
        string Actor,
        string Action,
        string EntityType,
        Guid EntityId,
        string? Before,
        string? After,
        string CorrelationId);
}