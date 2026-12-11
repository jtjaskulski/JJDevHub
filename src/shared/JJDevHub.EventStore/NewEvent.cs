namespace JJDevHub.EventStore
{
#pragma warning disable CS8851
    public sealed record NewEvent
    {
        public NewEvent(string type, ReadOnlyMemory<byte> payload, DateTimeOffset occurredAt)
        {
            if (string.IsNullOrWhiteSpace(type))
            {
                throw new ArgumentException("Typ zdarzenia jest pusty.", nameof(type));
            }

            if (payload.IsEmpty)
            {
                throw new ArgumentException("Payload zdarzenia jest pusty.", nameof(payload));
            }

            Type = type;
            Payload = payload.ToArray();
            OccurredAt = occurredAt;
        }

        public string Type { get; }

        public ReadOnlyMemory<byte> Payload { get; }

        public DateTimeOffset OccurredAt { get; }
    }
#pragma warning restore CS8851
}