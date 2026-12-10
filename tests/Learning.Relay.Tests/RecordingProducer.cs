using Learning.Application.Ports;
using Learning.Infrastructure.Messaging;

namespace Learning.Relay.Tests
{
    internal sealed class RecordingProducer : IOutboxProducer
    {
        public string? FailKey { get; init; }

        public bool AlwaysFail { get; init; }

        public bool Cancel { get; init; }

        public bool WaitForCancel { get; init; }

        public int ProduceCalls { get; private set; }

        public List<string> Keys { get; } = [];

        public async Task ProduceAsync(OutboxDelivery delivery, CancellationToken cancellationToken)
        {
            ProduceCalls++;
            Keys.Add(delivery.Key);
            if (Cancel)
            {
                throw new OperationCanceledException(cancellationToken);
            }

            if (WaitForCancel)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            cancellationToken.ThrowIfCancellationRequested();
            if (AlwaysFail || (FailKey is not null && delivery.Key == FailKey))
            {
                throw new InvalidOperationException("broker nie przyjął");
            }
        }
    }
}