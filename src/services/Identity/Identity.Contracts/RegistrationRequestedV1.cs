using JJDevHub.Shared.Kernel;

namespace Identity.Contracts
{
    [EventName("identity.registration-requested.v1")]
    public sealed record RegistrationRequestedV1(Guid RegistrationId, string Subject, DateTimeOffset OccurredAt);
}
