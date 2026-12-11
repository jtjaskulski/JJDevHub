namespace JJDevHub.EventStore
{
#pragma warning disable CS8851
    public sealed record StoredEvent(
        string StreamId,
        string Type,
        int Version,
        long Position,
        ReadOnlyMemory<byte> Payload,
        DateTimeOffset OccurredAt);
#pragma warning restore CS8851
}