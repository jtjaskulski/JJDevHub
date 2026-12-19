using System.Text.Json;
using System.Text.Json.Serialization;

namespace Contact.Contracts
{
    [JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
    [JsonSerializable(typeof(StudentInquiryReceivedV1))]
    [JsonSerializable(typeof(RecruiterInquiryReceivedV1))]
    public sealed partial class ContractJsonContext : JsonSerializerContext
    {
    }
}