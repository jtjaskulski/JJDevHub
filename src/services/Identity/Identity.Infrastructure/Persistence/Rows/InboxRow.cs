namespace Identity.Infrastructure.Persistence.Rows
{
    public sealed class InboxRow
    {
        public InboxRow(string consumer, Guid messageId)
        {
            Consumer = consumer;
            MessageId = messageId;
        }

        private InboxRow()
        {
            Consumer = "";
        }

        public string Consumer { get; private set; }

        public Guid MessageId { get; private set; }
    }
}
