using JJDevHub.Shared.Kernel;

namespace Cv.Contracts
{
    [EventName("cv.profile-revised.v1")]
    public sealed record ProfileRevisedV1(string HeadlinePl, string HeadlineEn, DateTimeOffset OccurredAt, bool Hidden = false);
}