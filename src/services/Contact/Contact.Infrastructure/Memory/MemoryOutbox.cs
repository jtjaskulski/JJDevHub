using Contact.Application.Ports;

namespace Contact.Infrastructure.Memory
{
    public sealed class MemoryOutbox : IOutbox
    {
        public List<OutboxMessage> Messages { get; } = [];

        public Task EnqueueAsync(OutboxMessage message, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Messages.Add(message);
            return Task.CompletedTask;
        }
    }
}