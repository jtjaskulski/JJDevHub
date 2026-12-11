namespace JJDevHub.EventStore
{
#pragma warning disable CS8851
    public sealed record StreamEvent(
        string Type,
        int Version,
        ReadOnlyMemory<byte> Payload,
        DateTimeOffset OccurredAt);
#pragma warning restore CS8851
}