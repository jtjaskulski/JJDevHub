using Learning.Application.Ports;
using Learning.Infrastructure.Messaging;

namespace Learning.Relay.Tests
{
    internal sealed class RecordingProducer : IOutboxProducer
    {
        public List<string> Keys { get; } = [];

        public string? FailKey { get; set; }

        public bool Cancel { get; set; }

        public Task ProduceAsync(OutboxDelivery delivery, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (Cancel)
            {
                throw new OperationCanceledException();
            }

            Keys.Add(delivery.Key);
            if (FailKey is not null && delivery.Key == FailKey)
            {
                throw new InvalidOperationException("broker nie przyjął");
            }

            return Task.CompletedTask;
        }
    }
}