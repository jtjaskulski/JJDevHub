using JJDevHub.Shared.Kernel;

namespace Cv.Domain
{
    [EventName("cv.profile-created.v1")]
    public sealed record ProfileCreated(LocalizedText Headline, DateTimeOffset OccurredAt, bool Hidden = false) : IDomainEvent;
}