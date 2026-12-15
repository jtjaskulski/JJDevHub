using JJDevHub.Shared.Kernel;

namespace Cv.Contracts
{
    [EventName("cv.education-created.v1")]
    public sealed record EducationCreatedV1(string TextPl, string TextEn, DateTimeOffset OccurredAt, bool Hidden = false);
}