using JJDevHub.Shared.Kernel;

namespace Cv.Contracts
{
    [EventName("cv.position-created.v1")]
    public sealed record PositionCreatedV1(string TextPl, string TextEn, DateTimeOffset OccurredAt, bool Hidden = false);
}