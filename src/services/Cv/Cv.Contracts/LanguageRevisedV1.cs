using JJDevHub.Shared.Kernel;

namespace Cv.Contracts
{
    [EventName("cv.language-revised.v1")]
    public sealed record LanguageRevisedV1(string TextPl, string TextEn, DateTimeOffset OccurredAt, bool Hidden = false);
}