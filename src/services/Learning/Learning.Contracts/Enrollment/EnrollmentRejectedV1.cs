using JJDevHub.Shared.Kernel;

namespace Learning.Contracts.Enrollment
{
    [EventName("learning.enrollment-rejected.v1")]
    public sealed record EnrollmentRejectedV1(Guid RegistrationId, string Subject, DateTimeOffset OccurredAt);
}
