using System.Globalization;

using Learning.Application.ReadModels;

namespace Learning.Api.Endpoints
{
    public static class RequestLanguage
    {
        public static ContentLanguage Read(string? header)
        {
            if (string.IsNullOrWhiteSpace(header))
            {
                return ContentLanguage.Polish;
            }

            ContentLanguage? selected = null;
            double selectedQuality = -1;
            string[] ranges = header.Split(',');
            foreach (string range in ranges)
            {
                if (!TryRange(range, out ContentLanguage language, out double quality))
                {
                    continue;
                }

                if (quality > selectedQuality)
                {
                    selected = language;
                    selectedQuality = quality;
                }
            }

            return selected ?? ContentLanguage.Polish;
        }

        private static bool TryRange(string range, out ContentLanguage language, out double quality)
        {
            language = ContentLanguage.Polish;
            quality = 1;
            string[] parts = range.Split(';');
            if (!TryLanguage(parts[0], out language))
            {
                return false;
            }

            if (parts.Length == 1)
            {
                return true;
            }

            return TryQuality(parts, out quality);
        }

        private static bool TryLanguage(string token, out ContentLanguage language)
        {
            language = ContentLanguage.Polish;
            string tag = token.Trim();
            if (tag.Length == 0)
            {
                return false;
            }

            if (IsTag(tag, "pl"))
            {
                language = ContentLanguage.Polish;
                return true;
            }

            if (IsTag(tag, "en"))
            {
                language = ContentLanguage.English;
                return true;
            }

            return false;
        }

        private static bool IsTag(string tag, string name)
        {
            if (tag.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return tag.StartsWith(name + "-", StringComparison.OrdinalIgnoreCase);
        }

        private static bool TryQuality(string[] parts, out double quality)
        {
            quality = 1;
            for (int index = 1; index < parts.Length; index++)
            {
                string part = parts[index].Trim();
                if (!part.StartsWith("q=", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                return double.TryParse(part[2..], NumberStyles.Float, CultureInfo.InvariantCulture, out quality)
                    && quality >= 0
                    && quality <= 1;
            }

            return true;
        }
    }
}