using Learning.Application.Ports;

namespace Learning.Application.Tests.Memory
{
    public sealed class RecordingOutbox : IOutbox
    {
        private readonly List<OutboxMessage> _messages = [];

        public IReadOnlyList<OutboxMessage> Messages => _messages;

        public Task EnqueueAsync(OutboxMessage message, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _messages.Add(message);
            return Task.CompletedTask;
        }
    }
}