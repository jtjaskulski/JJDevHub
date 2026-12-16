namespace Contact.Application.Push
{
    public static class PushText
    {
        public const int BodyMax = 80;

        public static string Student(string? topic, string message)
        {
            string source = string.IsNullOrWhiteSpace(topic) ? message : topic;
            return Cut(First(source));
        }

        public static string Recruiter(string name, string message)
        {
            string trimmedName = name.Trim();
            string line = First(message);
            if (trimmedName.Length == 0)
            {
                return Cut(line);
            }

            if (line.Length == 0)
            {
                return Cut(trimmedName);
            }

            return Cut(trimmedName + ": " + line);
        }

        private static string First(string value)
        {
            string normalized = value.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
            int breakAt = normalized.IndexOf('\n', StringComparison.Ordinal);
            if (breakAt >= 0)
            {
                normalized = normalized[..breakAt];
            }

            return normalized.Trim();
        }

        private static string Cut(string value)
        {
            if (value.Length <= BodyMax)
            {
                return value;
            }

            return value[..BodyMax];
        }
    }
}