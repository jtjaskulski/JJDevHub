using Identity.Application.Ports;
using Identity.Contracts;
using Identity.Infrastructure.Persistence;
using Identity.Infrastructure.Persistence.Rows;

namespace Identity.Infrastructure.Adapters
{
    public sealed class EfOutbox(IdentityDbContext context) : IOutbox
    {
        public Task EnqueueAsync(OutboxMessage message, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string payload = ContractJson.Serialize(message.Payload);
            context.OutboxMessages.Add(new OutboxRow(
                message.MessageId,
                message.Topic,
                message.Key,
                message.Type,
                message.SchemaVersion,
                payload,
                message.CorrelationId,
                message.TraceParent,
                message.OccurredAt));
            return Task.CompletedTask;
        }
    }
}
