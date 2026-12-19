namespace News.Application.Ports
{
    public sealed record OutboxMessage(
        Guid MessageId,
        string Topic,
        string Key,
        string Type,
        int SchemaVersion,
        string Payload,
        string? CorrelationId,
        int StreamVersion,
        DateTimeOffset OccurredAt);
}