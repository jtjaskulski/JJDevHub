using System.Security.Cryptography;
using System.Text.Json;

namespace Learning.Api.Endpoints
{
    public static class IdempotencyHash
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        public static bool TryNormalize(string? raw, out string key)
        {
            key = "";
            if (string.IsNullOrWhiteSpace(raw))
            {
                return false;
            }

            string candidate = raw.Trim();
            if (candidate.Length is 0 or > 200)
            {
                return false;
            }

            key = candidate;
            return true;
        }

        public static string Of(IIdempotentRequest request)
        {
            return Convert.ToHexString(SHA256.HashData(Utf8Json(request)));
        }

        public static byte[] Utf8Json(IIdempotentRequest request)
        {
            return JsonSerializer.SerializeToUtf8Bytes(request, request.GetType(), Json);
        }
    }
}