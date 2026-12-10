using Identity.Application.Ports;

namespace Identity.Application.Tests.Memory
{
    internal sealed class ScriptedOutbox : IOutbox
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
