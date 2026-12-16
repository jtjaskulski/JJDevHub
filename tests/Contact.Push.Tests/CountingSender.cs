using Contact.Application.Ports;

namespace Contact.Push.Tests
{
    internal sealed class CountingSender : IFcmSender
    {
        public int Calls { get; private set; }

        public List<FcmNotice> Notices { get; } = [];

        public bool Enabled { get; init; } = true;

        public bool ThrowOnSend { get; init; }

        public void Skip()
        {
        }

        public Task SendAsync(FcmNotice notice, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Calls++;
            Notices.Add(notice);
            if (ThrowOnSend)
            {
                throw new InvalidOperationException("Wysyłka FCM nie doszła.");
            }

            return Task.CompletedTask;
        }
    }
}