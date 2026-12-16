using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Contact.Infrastructure.Push
{
    public sealed partial class ServiceAccount
    {
        private ServiceAccount(string projectId, string clientEmail, string privateKey, Uri tokenUri)
        {
            ProjectId = projectId;
            ClientEmail = clientEmail;
            PrivateKey = privateKey;
            TokenUri = tokenUri;
        }

        public string ProjectId { get; }

        public string ClientEmail { get; }

        public string PrivateKey { get; }

        public Uri TokenUri { get; }

        public static ServiceAccount Parse(string raw)
        {
            string trimmed = raw.Trim();
            string json = trimmed.StartsWith('{') ? trimmed : ReadFile(trimmed);
            return FromJson(json);
        }

        public override string ToString()
        {
            return "ServiceAccount";
        }

        private static string ReadFile(string path)
        {
            try
            {
                return File.ReadAllText(path);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                throw new InvalidOperationException(PushStartup.MissingAccount);
            }
        }

        private static ServiceAccount FromJson(string json)
        {
            try
            {
                using JsonDocument document = JsonDocument.Parse(json);
                JsonElement root = document.RootElement;
                return Create(
                    Text(root, "project_id"),
                    Text(root, "client_email"),
                    Text(root, "private_key"),
                    Optional(root, "token_uri") ?? "https://oauth2.googleapis.com/token");
            }
            catch (JsonException)
            {
                throw new InvalidOperationException(PushStartup.MissingAccount);
            }
        }

        private static ServiceAccount Create(string projectId, string clientEmail, string privateKey, string tokenUri)
        {
            if (!ProjectIdPattern().IsMatch(projectId) || !EmailLooksValid(clientEmail) || !KeyLooksPresent(privateKey))
            {
                throw new InvalidOperationException(PushStartup.MissingAccount);
            }

            if (!Uri.TryCreate(tokenUri, UriKind.Absolute, out Uri? uri) || uri.Scheme != Uri.UriSchemeHttps)
            {
                throw new InvalidOperationException(PushStartup.MissingAccount);
            }

            try
            {
                using RSA rsa = RSA.Create();
                rsa.ImportFromPem(privateKey);
            }
            catch (CryptographicException)
            {
                throw new InvalidOperationException(PushStartup.MissingAccount);
            }

            return new ServiceAccount(projectId, clientEmail, privateKey, uri);
        }

        private static bool EmailLooksValid(string clientEmail)
        {
            return !string.IsNullOrWhiteSpace(clientEmail) && clientEmail.Contains('@');
        }

        private static bool KeyLooksPresent(string privateKey)
        {
            return privateKey.Contains("BEGIN", StringComparison.Ordinal)
                && privateKey.Contains("PRIVATE KEY", StringComparison.Ordinal);
        }

        private static string Text(JsonElement root, string name)
        {
            if (!root.TryGetProperty(name, out JsonElement value) || value.ValueKind != JsonValueKind.String)
            {
                return "";
            }

            return value.GetString() ?? "";
        }

        private static string? Optional(JsonElement root, string name)
        {
            string value = Text(root, name);
            if (value.Length == 0)
            {
                return null;
            }

            return value;
        }

        [GeneratedRegex("^[a-z][a-z0-9-]{4,28}[a-z0-9]$", RegexOptions.CultureInvariant)]
        private static partial Regex ProjectIdPattern();
    }
}