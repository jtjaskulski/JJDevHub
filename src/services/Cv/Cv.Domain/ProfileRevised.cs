using JJDevHub.Shared.Kernel;

namespace Cv.Domain
{
    [EventName("cv.profile-revised.v1")]
    public sealed record ProfileRevised(LocalizedText Headline, DateTimeOffset OccurredAt) : IDomainEvent;
}