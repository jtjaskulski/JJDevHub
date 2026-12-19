namespace Contact.Application.Ports
{
    public interface IPushDeliveries
    {
        Task<PushDeliveryState?> FindAsync(Guid messageId, CancellationToken cancellationToken);

        Task<bool> TryClaimAsync(Guid messageId, string channel, CancellationToken cancellationToken);

        Task MarkSentAsync(Guid messageId, DateTimeOffset sentAt, CancellationToken cancellationToken);

        Task MarkSkippedAsync(Guid messageId, string channel, DateTimeOffset skippedAt, CancellationToken cancellationToken);
    }
}