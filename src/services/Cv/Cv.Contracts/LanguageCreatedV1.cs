using JJDevHub.Shared.Kernel;

namespace Cv.Contracts
{
    [EventName("cv.language-created.v1")]
    public sealed record LanguageCreatedV1(string TextPl, string TextEn, DateTimeOffset OccurredAt, bool Hidden = false);
}