using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace News.Contracts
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
            JsonTypeInfo? info = Resolve(typeof(T));
            if (info is JsonTypeInfo<T> typed)
            {
                return typed;
            }

            throw new InvalidOperationException($"Type {typeof(T).Name} is not in ContractJsonContext.");
        }

        private static JsonTypeInfo? Resolve(Type type)
        {
            if (type == typeof(ArticleCreatedV1))
            {
                return ContractJsonContext.Default.ArticleCreatedV1;
            }

            if (type == typeof(ArticleRevisedV1))
            {
                return ContractJsonContext.Default.ArticleRevisedV1;
            }

            if (type == typeof(ArticlePublishedV1))
            {
                return ContractJsonContext.Default.ArticlePublishedV1;
            }

            return null;
        }
    }
}