using JJDevHub.Shared.Kernel;

namespace Cv.Contracts
{
    [EventName("cv.activity-revised.v1")]
    public sealed record ActivityRevisedV1(string TextPl, string TextEn, DateTimeOffset OccurredAt, bool Hidden = false);
}