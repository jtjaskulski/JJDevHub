using Learning.Application.Ports;
using Learning.Contracts;
using Learning.Infrastructure.Persistence;
using Learning.Infrastructure.Persistence.Rows;
using Learning.Infrastructure.Telemetry;

namespace Learning.Infrastructure.Adapters
{
    public sealed class EfOutbox(LearningDbContext context) : IOutbox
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
                LearningTelemetry.ResolveTraceParent(message.TraceParent),
                message.OccurredAt));
            return Task.CompletedTask;
        }
    }
}