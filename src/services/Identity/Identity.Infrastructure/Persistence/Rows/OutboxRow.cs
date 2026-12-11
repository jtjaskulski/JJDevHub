namespace Identity.Infrastructure.Persistence.Rows
{
    public sealed class OutboxRow
    {
        public OutboxRow(
            Guid messageId,
            string topic,
            string key,
            string type,
            int schemaVersion,
            string payload,
            string? correlationId,
            string? traceParent,
            DateTimeOffset occurredAt)
        {
            MessageId = messageId;
            Topic = topic;
            Key = key;
            Type = type;
            SchemaVersion = schemaVersion;
            Payload = payload;
            CorrelationId = correlationId;
            TraceParent = traceParent;
            OccurredAt = occurredAt;
            Attempts = 0;
        }

        private OutboxRow()
        {
        }

        public long Id { get; private set; }

        public Guid MessageId { get; private set; }

        public string Topic { get; private set; } = "";

        public string Key { get; private set; } = "";

        public string Type { get; private set; } = "";

        public int SchemaVersion { get; private set; }

        public string Payload { get; private set; } = "";

        public string? CorrelationId { get; private set; }

        public string? TraceParent { get; private set; }

        public DateTimeOffset OccurredAt { get; private set; }

        public DateTimeOffset? PublishedAt { get; private set; }

        public int Attempts { get; private set; }

        public string? LastError { get; private set; }
    }
}
