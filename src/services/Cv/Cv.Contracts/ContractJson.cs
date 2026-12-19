using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Cv.Contracts
{
    public static class ContractJson
    {
        public static string Serialize<T>(T value)
        {
            return JsonSerializer.Serialize(value, Info<T>());
        }

        public static T Deserialize<T>(string json)
            where T : class
        {
            T? value = JsonSerializer.Deserialize(json, Info<T>());
            if (value is null)
            {
                throw new InvalidOperationException($"Type {typeof(T).Name} did not deserialize.");
            }

            return value;
        }

        private static JsonTypeInfo<T> Info<T>()
        {
            JsonTypeInfo? info = ContractJsonContext.Default.GetTypeInfo(typeof(T));
            if (info is JsonTypeInfo<T> typed)
            {
                return typed;
            }

            throw new InvalidOperationException($"Type {typeof(T).Name} is not in ContractJsonContext.");
        }
    }
}