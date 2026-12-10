namespace Identity.Application.Ports
{
    public sealed record OutboxDelivery(
        long Id,
        Guid MessageId,
        string Topic,
        string Key,
        string Type,
        int SchemaVersion,
        string Payload,
        string? CorrelationId,
        string? TraceParent);
}
