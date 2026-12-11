namespace Identity.Application.Ports
{
    public interface IInbox
    {
        Task<bool> TryRegisterAsync(string consumer, Guid messageId, CancellationToken cancellationToken);
    }
}
