using JJDevHub.Shared.Kernel;

namespace Cv.Contracts
{
    [EventName("cv.position-revised.v1")]
    public sealed record PositionRevisedV1(string TextPl, string TextEn, DateTimeOffset OccurredAt, bool Hidden = false);
}