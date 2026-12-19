using JJDevHub.Shared.Kernel;

namespace Cv.Contracts
{
    [EventName("cv.profile-created.v1")]
    public sealed record ProfileCreatedV1(string HeadlinePl, string HeadlineEn, DateTimeOffset OccurredAt, bool Hidden = false);
}