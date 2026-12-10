using System.Text.Json;
using System.Text.Json.Serialization;

namespace Identity.Contracts
{
    [JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
    [JsonSerializable(typeof(RegistrationRequestedV1))]
    public sealed partial class ContractJsonContext : JsonSerializerContext
    {
    }
}
