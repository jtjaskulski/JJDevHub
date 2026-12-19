namespace Contact.Infrastructure.Persistence.Rows
{
    public sealed class PushDeliveryRow
    {
        public PushDeliveryRow(Guid messageId, string channel, int attempts, DateTimeOffset? skippedAt)
        {
            MessageId = messageId;
            Channel = channel;
            Attempts = attempts;
            SkippedAt = skippedAt;
        }

        private PushDeliveryRow()
        {
        }

        public Guid MessageId { get; private set; }

        public string Channel { get; private set; } = "";

        public DateTimeOffset? SentAt { get; private set; }

        public DateTimeOffset? SkippedAt { get; private set; }

        public int Attempts { get; private set; }

        public void Attempt()
        {
            Attempts += 1;
        }

        public void Send(DateTimeOffset sentAt)
        {
            SentAt = sentAt;
        }

        public void Skip(string channel, DateTimeOffset skippedAt)
        {
            Channel = channel;
            SkippedAt = skippedAt;
        }
    }
}