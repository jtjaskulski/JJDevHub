using JJDevHub.Shared.Kernel;

namespace Learning.Contracts.Integration
{
    [EventName("learning.integration-state.v1")]
    public sealed record IntegrationStateV1(
        string Kind,
        string Slug,
        string NamePl,
        string NameEn,
        bool Deleted,
        DateTimeOffset OccurredAt,
        int StateVersion)
    {
        public const string TechnologyKind = "technology";

        public const string CourseKind = "course";
    }
}