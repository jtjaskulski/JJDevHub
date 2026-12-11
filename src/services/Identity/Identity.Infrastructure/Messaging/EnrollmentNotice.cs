namespace Identity.Infrastructure.Messaging
{
    public sealed record EnrollmentNotice(Guid RegistrationId, string? Subject, DateTimeOffset OccurredAt);
}
