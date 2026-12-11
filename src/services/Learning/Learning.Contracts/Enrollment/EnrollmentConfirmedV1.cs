using JJDevHub.Shared.Kernel;

namespace Learning.Contracts.Enrollment
{
    [EventName("learning.enrollment-confirmed.v1")]
    public sealed record EnrollmentConfirmedV1(Guid RegistrationId, string Subject, DateTimeOffset OccurredAt);
}
