using JJDevHub.Shared.Kernel;

namespace Cv.Domain
{
    [EventName("cv.education-created.v1")]
    public sealed record EducationCreated(LocalizedText Text, DateTimeOffset OccurredAt, bool Hidden = false) : IDomainEvent;
}