using JJDevHub.Shared.Kernel;

namespace Cv.Domain
{
    [EventName("cv.education-revised.v1")]
    public sealed record EducationRevised(LocalizedText Text, DateTimeOffset OccurredAt, bool Hidden = false) : IDomainEvent;
}