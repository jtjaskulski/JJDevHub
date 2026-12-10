namespace Identity.Application.Ports
{
    public sealed record OutboxMessage(
        Guid MessageId,
        string Topic,
        string Key,
        string Type,
        int SchemaVersion,
        object Payload,
        string? CorrelationId,
        string? TraceParent,
        DateTimeOffset OccurredAt);
}
