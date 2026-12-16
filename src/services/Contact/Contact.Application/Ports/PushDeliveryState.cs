namespace Contact.Application.Ports
{
    public sealed record PushDeliveryState(
        Guid MessageId,
        string Channel,
        DateTimeOffset? SentAt,
        DateTimeOffset? SkippedAt,
        int Attempts);
}