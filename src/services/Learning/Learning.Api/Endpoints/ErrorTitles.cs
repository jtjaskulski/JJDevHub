using System.Globalization;
using System.Resources;

namespace Learning.Api.Endpoints
{
    public static class ErrorTitles
    {
        private static readonly ResourceManager Resources = new(
            "Learning.Api.Resources.Errors",
            typeof(ErrorTitles).Assembly);

        public static string For(string code, string? acceptLanguage)
        {
            string? title = Resources.GetString(code, CultureOf(acceptLanguage));
            if (!string.IsNullOrWhiteSpace(title))
            {
                return title;
            }

            string? polish = Resources.GetString(code, CultureInfo.GetCultureInfo("pl"));
            if (!string.IsNullOrWhiteSpace(polish))
            {
                return polish;
            }

            return code;
        }

        private static CultureInfo CultureOf(string? acceptLanguage)
        {
            if (string.IsNullOrWhiteSpace(acceptLanguage))
            {
                return CultureInfo.GetCultureInfo("pl");
            }

            string token = Token(acceptLanguage);
            if (token.StartsWith("en", StringComparison.OrdinalIgnoreCase))
            {
                return CultureInfo.GetCultureInfo("en");
            }

            return CultureInfo.GetCultureInfo("pl");
        }

        private static string Token(string acceptLanguage)
        {
            string first = acceptLanguage.Split(',')[0].Trim();
            int quality = first.IndexOf(';');
            if (quality >= 0)
            {
                return first[..quality].Trim();
            }

            return first;
        }
    }
}