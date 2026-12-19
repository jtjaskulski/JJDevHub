using JJDevHub.Shared.Kernel;

namespace Cv.Domain
{
    [EventName("cv.language-created.v1")]
    public sealed record LanguageCreated(LocalizedText Text, DateTimeOffset OccurredAt, bool Hidden = false) : IDomainEvent;
}