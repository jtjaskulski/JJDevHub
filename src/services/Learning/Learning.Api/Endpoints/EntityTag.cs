using System.Globalization;

namespace Learning.Api.Endpoints
{
    public static class EntityTag
    {
        public static string Format(int version)
        {
            return $"\"v{version}\"";
        }

        public static bool TryParse(string? header, out int version)
        {
            version = 0;
            if (string.IsNullOrWhiteSpace(header))
            {
                return false;
            }

            string token = header.Trim();
            if (token.Contains(',', StringComparison.Ordinal) || token.Contains('*', StringComparison.Ordinal))
            {
                return false;
            }

            if (token.StartsWith("W/", StringComparison.Ordinal))
            {
                return false;
            }

            if (token.Length < 4 || token[0] != '"' || token[^1] != '"')
            {
                return false;
            }

            string body = token[1..^1];
            if (body.Length < 2 || body[0] != 'v')
            {
                return false;
            }

            return int.TryParse(body[1..], NumberStyles.None, CultureInfo.InvariantCulture, out version) && version > 0;
        }
    }
}