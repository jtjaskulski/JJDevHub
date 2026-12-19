using JJDevHub.Shared.Kernel;

namespace Cv.Domain
{
    [EventName("cv.language-revised.v1")]
    public sealed record LanguageRevised(LocalizedText Text, DateTimeOffset OccurredAt, bool Hidden = false) : IDomainEvent;
}