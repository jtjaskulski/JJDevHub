using System.Text.Json;
using System.Text.Json.Serialization;

namespace Cv.Contracts
{
    [JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
    [JsonSerializable(typeof(ProfileCreatedV1))]
    [JsonSerializable(typeof(ProfileRevisedV1))]
    [JsonSerializable(typeof(PositionCreatedV1))]
    [JsonSerializable(typeof(PositionRevisedV1))]
    [JsonSerializable(typeof(ProjectCreatedV1))]
    [JsonSerializable(typeof(ProjectRevisedV1))]
    [JsonSerializable(typeof(EducationCreatedV1))]
    [JsonSerializable(typeof(EducationRevisedV1))]
    [JsonSerializable(typeof(ActivityCreatedV1))]
    [JsonSerializable(typeof(ActivityRevisedV1))]
    [JsonSerializable(typeof(LanguageCreatedV1))]
    [JsonSerializable(typeof(LanguageRevisedV1))]
    [JsonSerializable(typeof(SkillCreatedV1))]
    [JsonSerializable(typeof(SkillRevisedV1))]
    [JsonSerializable(typeof(SkillRemovedV1))]
    public sealed partial class ContractJsonContext : JsonSerializerContext
    {
    }
}