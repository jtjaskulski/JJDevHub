using Learning.Contracts.Integration;
using Learning.Domain;

namespace Learning.Application.Integration
{
    internal static class TechnologyIntegration
    {
        public static IntegrationStateV1 State(Technology technology, DateTimeOffset occurredAt)
        {
            return new IntegrationStateV1(
                IntegrationStateV1.TechnologyKind,
                technology.Slug.Value,
                technology.Name.Polish ?? "",
                technology.Name.English ?? "",
                false,
                occurredAt,
                technology.Version);
        }
    }
}