using JJDevHub.Shared.Kernel;

namespace Cv.Contracts
{
    [EventName("cv.education-revised.v1")]
    public sealed record EducationRevisedV1(string TextPl, string TextEn, DateTimeOffset OccurredAt, bool Hidden = false);
}