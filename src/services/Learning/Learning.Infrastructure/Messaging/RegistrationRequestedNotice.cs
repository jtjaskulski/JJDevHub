namespace Learning.Infrastructure.Messaging
{
    public sealed record RegistrationRequestedNotice(Guid RegistrationId, string? Subject, DateTimeOffset OccurredAt);
}
