using System.Text.Json;

using Cv.Application;

namespace Cv.Infrastructure.Read
{
    public static class SectionFold
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        public static string Serialize(SectionBody body)
        {
            return JsonSerializer.Serialize(body, Json);
        }

        public static SectionBody Read(string json)
        {
            SectionBody? body = JsonSerializer.Deserialize<SectionBody>(json, Json);
            if (body is null)
            {
                throw new InvalidOperationException("Brak treści sekcji.");
            }

            return body;
        }

        public static bool TryKind(string type, out string kind)
        {
            if (!TrySplit(type, out kind, out string action))
            {
                return false;
            }

            if (action == "removed")
            {
                return kind == SectionKinds.Skill;
            }

            return kind == SectionKinds.Profile
                || kind == SectionKinds.Position
                || kind == SectionKinds.Project
                || kind == SectionKinds.Education
                || kind == SectionKinds.Activity
                || kind == SectionKinds.Language
                || kind == SectionKinds.Skill;
        }

        public static SectionDecision Apply(
            SectionDocument? current,
            string key,
            string type,
            string json,
            int streamVersion)
        {
            if (streamVersion < 1 || !Guid.TryParse(key, out Guid id) || id == Guid.Empty)
            {
                return SectionDecision.Reject();
            }

            if (current is not null && (current.Id != id || streamVersion <= current.Version))
            {
                return SectionDecision.Stale();
            }

            if (!TryKind(type, out string kind) || !TrySplit(type, out _, out string action))
            {
                return SectionDecision.Reject();
            }

            try
            {
                return Map(current, id, kind, action, json, streamVersion);
            }
            catch (JsonException)
            {
                return SectionDecision.Reject();
            }
            catch (InvalidOperationException)
            {
                return SectionDecision.Reject();
            }
        }

        private static SectionDecision Map(
            SectionDocument? current,
            Guid id,
            string kind,
            string action,
            string json,
            int streamVersion)
        {
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;
            if (!HiddenOf(root, out bool hidden))
            {
                return SectionDecision.Reject();
            }

            if (action == "removed")
            {
                SectionBody kept = current?.Body ?? Blank();
                return Write(kind, id, kept, current?.Hidden ?? false, streamVersion, true);
            }

            if (action == "revised" && (current is null || current.Kind != kind || current.Removed))
            {
                return SectionDecision.Reject();
            }

            if (!BodyOf(kind, action, root, current, out SectionBody body))
            {
                return SectionDecision.Reject();
            }

            return Write(kind, id, body, hidden, streamVersion, false);
        }

        private static bool BodyOf(
            string kind,
            string action,
            JsonElement root,
            SectionDocument? current,
            out SectionBody body)
        {
            body = Blank();
            if (kind == SectionKinds.Profile)
            {
                body = new SectionBody(Text(root, "headlinePl"), Text(root, "headlineEn"), null, null, null, null, null);
                return true;
            }

            if (kind == SectionKinds.Project)
            {
                if (!Slugs(root, out string[] slugs))
                {
                    return false;
                }

                body = new SectionBody(null, null, Text(root, "textPl"), Text(root, "textEn"), slugs, null, null);
                return true;
            }

            if (kind == SectionKinds.Skill)
            {
                string? slug = action == "revised" ? current?.Body.TechnologySlug : Text(root, "technologySlug");
                string? level = Text(root, "level");
                if (string.IsNullOrWhiteSpace(slug) || string.IsNullOrWhiteSpace(level))
                {
                    return false;
                }

                body = new SectionBody(null, null, null, null, null, slug, level);
                return true;
            }

            body = new SectionBody(null, null, Text(root, "textPl"), Text(root, "textEn"), null, null, null);
            return true;
        }

        private static bool HiddenOf(JsonElement root, out bool hidden)
        {
            hidden = false;
            if (!root.TryGetProperty("hidden", out JsonElement value))
            {
                return true;
            }

            if (value.ValueKind == JsonValueKind.True)
            {
                hidden = true;
                return true;
            }

            return value.ValueKind == JsonValueKind.False;
        }

        private static bool Slugs(JsonElement root, out string[] slugs)
        {
            slugs = [];
            if (!root.TryGetProperty("technologySlugs", out JsonElement value) || value.ValueKind != JsonValueKind.Array)
            {
                return false;
            }

            var list = new List<string>();
            foreach (JsonElement item in value.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.String)
                {
                    return false;
                }

                list.Add(item.GetString() ?? "");
            }

            slugs = list.ToArray();
            return true;
        }

        private static bool TrySplit(string type, out string kind, out string action)
        {
            const string Prefix = "cv.";
            const string Suffix = ".v1";
            kind = "";
            action = "";
            if (!type.StartsWith(Prefix, StringComparison.Ordinal) || !type.EndsWith(Suffix, StringComparison.Ordinal))
            {
                return false;
            }

            string name = type[Prefix.Length..^Suffix.Length];
            int dash = name.LastIndexOf('-');
            if (dash <= 0 || dash >= name.Length - 1)
            {
                return false;
            }

            kind = name[..dash];
            action = name[(dash + 1)..];
            return action is "created" or "revised" or "removed";
        }

        private static string? Text(JsonElement root, string name)
        {
            if (!root.TryGetProperty(name, out JsonElement value) || value.ValueKind == JsonValueKind.Null)
            {
                return null;
            }

            if (value.ValueKind != JsonValueKind.String)
            {
                throw new InvalidOperationException("Zła treść sekcji.");
            }

            return value.GetString();
        }

        private static SectionDecision Write(string kind, Guid id, SectionBody body, bool hidden, int streamVersion, bool removed)
        {
            return SectionDecision.Write(new SectionDocument(kind, id, body, hidden, removed, streamVersion));
        }

        private static SectionBody Blank()
        {
            return new SectionBody(null, null, null, null, null, null, null);
        }
    }
}