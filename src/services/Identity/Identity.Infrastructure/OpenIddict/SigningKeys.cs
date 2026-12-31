using System.Security.Cryptography;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;

namespace Identity.Infrastructure.OpenIddict
{
    internal static class SigningKeys
    {
        internal const string MachineSigningPath = "/etc/jjdevhub/identity-signing.pem";

        internal const string MachineEncryptionPath = "/etc/jjdevhub/identity-encryption.pem";

        internal const string SigningKeyId = "identity-signing";

        internal const string EncryptionKeyId = "identity-encryption";

        private static readonly List<RSA> Kept = [];

        internal readonly record struct Decision(bool Ephemeral);

        internal static Decision Describe(IHostEnvironment environment, IConfiguration configuration)
        {
            (bool ephemeral, SecurityKey? signing, SecurityKey? encryption) = Load(environment, configuration);
            if (!ephemeral && (signing is null || encryption is null))
            {
                throw new InvalidOperationException("Brak klucza podpisu Identity.");
            }

            return new Decision(ephemeral);
        }

        internal static (bool Ephemeral, SecurityKey? Signing, SecurityKey? Encryption) Load(
            IHostEnvironment environment,
            IConfiguration configuration)
        {
            if (configuration.GetValue("Identity:EphemeralKeys", false))
            {
                if (!environment.IsDevelopment())
                {
                    throw new InvalidOperationException("Klucz efemeryczny jest tylko w Development.");
                }

                return (true, null, null);
            }

            if (environment.IsDevelopment())
            {
                return Development(configuration);
            }

            string signingPath = ConfiguredOrMachine(configuration, "Identity:SigningKeyPath", MachineSigningPath);
            string encryptionPath = ConfiguredOrMachine(configuration, "Identity:EncryptionKeyPath", MachineEncryptionPath);
            return (
                false,
                FromFile(signingPath, SigningKeyId, restricted: true),
                FromFile(encryptionPath, EncryptionKeyId, restricted: true));
        }

        private static (bool Ephemeral, SecurityKey? Signing, SecurityKey? Encryption) Development(
            IConfiguration configuration)
        {
            string? signingPem = configuration["Identity:SigningKeyPem"];
            string? encryptionPem = configuration["Identity:EncryptionKeyPem"];
            if (!string.IsNullOrWhiteSpace(signingPem) && !string.IsNullOrWhiteSpace(encryptionPem))
            {
                return (false, FromPem(signingPem, SigningKeyId), FromPem(encryptionPem, EncryptionKeyId));
            }

            string? signingPath = Environment.GetEnvironmentVariable("IDENTITY_SIGNING_KEY_PATH");
            string? encryptionPath = Environment.GetEnvironmentVariable("IDENTITY_ENCRYPTION_KEY_PATH");
            if (!string.IsNullOrWhiteSpace(signingPath) && !string.IsNullOrWhiteSpace(encryptionPath))
            {
                return (
                    false,
                    FromFile(signingPath, SigningKeyId, restricted: false),
                    FromFile(encryptionPath, EncryptionKeyId, restricted: false));
            }

            throw new InvalidOperationException("Brak klucza podpisu Identity.");
        }

        private static string ConfiguredOrMachine(IConfiguration configuration, string key, string machinePath)
        {
            string? configured = configuration[key];
            if (string.IsNullOrWhiteSpace(configured))
            {
                return machinePath;
            }

            return configured;
        }

        private static SecurityKey FromFile(string path, string keyId, bool restricted)
        {
            if (Directory.Exists(path))
            {
                throw new InvalidOperationException("Klucz Identity jest katalogiem.");
            }

            if (!File.Exists(path))
            {
                throw new InvalidOperationException("Brak pliku klucza Identity.");
            }

            if (restricted)
            {
                RequireOwnerOnly(path);
            }

            try
            {
                return FromPem(File.ReadAllText(path), keyId);
            }
            catch (UnauthorizedAccessException)
            {
                throw new InvalidOperationException("Brak odczytu klucza Identity.");
            }
        }

        private static void RequireOwnerOnly(string path)
        {
            if (!OperatingSystem.IsLinux())
            {
                return;
            }

            UnixFileMode mode = File.GetUnixFileMode(path);
            UnixFileMode expected = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            if (mode != expected)
            {
                throw new InvalidOperationException("Klucz Identity ma mieć uprawnienie 600.");
            }
        }

        private static SecurityKey FromPem(string pem, string keyId)
        {
            var rsa = RSA.Create();
            try
            {
                rsa.ImportFromPem(pem);
            }
            catch (Exception exception) when (exception is ArgumentException or CryptographicException)
            {
                rsa.Dispose();
                throw new InvalidOperationException("Klucz Identity jest nieczytelny.");
            }

            Kept.Add(rsa);
            return new RsaSecurityKey(rsa)
            {
                KeyId = keyId,
            };
        }
    }
}