using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;

namespace JJDevHub.Shared.Kernel
{
    public static partial class EventName
    {
        public static string For<T>()
        {
            EventNameAttribute? attribute = typeof(T).GetCustomAttribute<EventNameAttribute>(inherit: false);
            if (attribute is null || string.IsNullOrWhiteSpace(attribute.Name) || !NamePattern().IsMatch(attribute.Name))
            {
                throw new InvalidOperationException($"Type {typeof(T).Name} has no usable EventNameAttribute.");
            }

            return attribute.Name;
        }

        public static int SchemaVersion<T>()
        {
            string name = For<T>();
            int marker = name.LastIndexOf(".v", StringComparison.Ordinal);
            if (marker < 0 || marker + 2 >= name.Length)
            {
                throw new InvalidOperationException($"Type {typeof(T).Name} has no schema version.");
            }

            string digits = name[(marker + 2)..];
            if (!int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out int version))
            {
                throw new InvalidOperationException($"Type {typeof(T).Name} has no schema version.");
            }

            return version;
        }

        [GeneratedRegex("^[a-z][a-z0-9]*\\.[a-z0-9]+(-[a-z0-9]+)*\\.v[1-9][0-9]*$", RegexOptions.CultureInvariant)]
        private static partial Regex NamePattern();
    }
}