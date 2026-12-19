using JJDevHub.Shared.Kernel;

namespace Cv.Contracts
{
    [EventName("cv.activity-created.v1")]
    public sealed record ActivityCreatedV1(string TextPl, string TextEn, DateTimeOffset OccurredAt, bool Hidden = false);
}