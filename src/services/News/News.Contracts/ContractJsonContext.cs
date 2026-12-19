using System.Text.Json;
using System.Text.Json.Serialization;

namespace News.Contracts
{
    [JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
    [JsonSerializable(typeof(ArticleCreatedV1))]
    [JsonSerializable(typeof(ArticleRevisedV1))]
    [JsonSerializable(typeof(ArticlePublishedV1))]
    public sealed partial class ContractJsonContext : JsonSerializerContext
    {
    }
}