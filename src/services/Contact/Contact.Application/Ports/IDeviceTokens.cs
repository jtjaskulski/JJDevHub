namespace Contact.Application.Ports
{
    public interface IDeviceTokens
    {
        Task SaveAsync(string ownerSub, string token, string platform, DateTimeOffset registeredAt, CancellationToken cancellationToken);

        Task RemoveAsync(string ownerSub, string token, CancellationToken cancellationToken);

        Task<OwnerDevice?> FindAsync(string token, CancellationToken cancellationToken);

        Task<IReadOnlyList<string>> ListTokensAsync(CancellationToken cancellationToken);
    }
}