using Contact.Application.Ports;
using Contact.Contracts;
using Contact.Infrastructure.Persistence;
using Contact.Infrastructure.Persistence.Rows;

namespace Contact.Infrastructure.Adapters
{
    public sealed class EfOutbox(ContactDbContext context) : IOutbox
    {
        public Task EnqueueAsync(OutboxMessage message, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            context.OutboxMessages.Add(new OutboxRow(
                message.MessageId,
                message.Topic,
                message.Key,
                message.Type,
                message.SchemaVersion,
                ContractJson.Serialize(message.Payload),
                message.CorrelationId,
                message.TraceParent,
                message.OccurredAt));
            return Task.CompletedTask;
        }
    }
}