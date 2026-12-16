namespace Contact.Application.Ports
{
    public interface IFcmSender
    {
        bool Enabled { get; }

        void Skip();

        Task SendAsync(FcmNotice notice, CancellationToken cancellationToken);
    }
}