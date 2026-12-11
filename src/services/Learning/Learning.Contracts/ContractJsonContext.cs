using System.Text.Json;
using System.Text.Json.Serialization;

using Learning.Contracts.Catalog;
using Learning.Contracts.Enrollment;
using Learning.Contracts.Integration;

namespace Learning.Contracts
{
    [JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
    [JsonSerializable(typeof(TechnologyPublishedV1))]
    [JsonSerializable(typeof(CoursePublishedV1))]
    [JsonSerializable(typeof(LessonPublishedV1))]
    [JsonSerializable(typeof(LessonPublishedV2))]
    [JsonSerializable(typeof(LessonRevisedV1))]
    [JsonSerializable(typeof(IntegrationStateV1))]
    [JsonSerializable(typeof(EnrollmentConfirmedV1))]
    [JsonSerializable(typeof(EnrollmentRejectedV1))]
    public sealed partial class ContractJsonContext : JsonSerializerContext
    {
    }
}