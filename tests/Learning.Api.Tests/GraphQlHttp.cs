using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

using JJDevHub.Testing;

namespace Learning.Api.Tests
{
    public static class GraphQlHttp
    {
        public static HttpRequestMessage Post(string query, string? role = null)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/graphql");
            if (role is not null)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue(
                    "Bearer",
                    JwksStub.Shared.Issue(role, role));
            }

            request.Content = new StringContent(
                "{\"query\":" + JsonSerializer.Serialize(query) + "}",
                Encoding.UTF8,
                "application/json");
            return request;
        }

        public static string? ErrorCode(string json)
        {
            using JsonDocument document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("errors", out JsonElement errors) || errors.GetArrayLength() == 0)
            {
                return null;
            }

            JsonElement first = errors[0];
            if (!first.TryGetProperty("extensions", out JsonElement extensions))
            {
                return null;
            }

            if (!extensions.TryGetProperty("code", out JsonElement code))
            {
                return null;
            }

            return code.GetString();
        }

        public static string? PublishedId(string json)
        {
            using JsonDocument document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("data", out JsonElement data) || data.ValueKind == JsonValueKind.Null)
            {
                return null;
            }

            if (!data.TryGetProperty("publishCourse", out JsonElement payload) || payload.ValueKind == JsonValueKind.Null)
            {
                return null;
            }

            return payload.GetProperty("id").GetString();
        }
    }
}