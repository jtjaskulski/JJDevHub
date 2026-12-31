using System.Security.Cryptography;

using Identity.Infrastructure.OpenIddict;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

using Shouldly;

namespace Identity.Infrastructure.Tests
{
    public sealed class SigningKeyTests
    {
        [Fact]
        public void Machine_paths_are_outside_the_repository()
        {
            SigningKeys.MachineSigningPath.ShouldBe("/etc/jjdevhub/identity-signing.pem");
            SigningKeys.MachineEncryptionPath.ShouldBe("/etc/jjdevhub/identity-encryption.pem");
        }

        [Fact]
        public void Missing_signing_file_fails()
        {
            var environment = new HostEnvironment("Production");
            string missing = Path.Combine(Path.GetTempPath(), "jjdevhub-missing-" + Guid.NewGuid().ToString("N") + ".pem");
            IConfiguration configuration = Config(
            [
                ("Identity:SigningKeyPath", missing),
                ("Identity:EncryptionKeyPath", missing),
            ]);

            Should.Throw<InvalidOperationException>(() => SigningKeys.Describe(environment, configuration));
        }

        [Fact]
        public void Directory_instead_of_pem_fails()
        {
            string signing = Path.Combine(Path.GetTempPath(), "jjdevhub-dir-" + Guid.NewGuid().ToString("N"));
            string encryption = Path.Combine(Path.GetTempPath(), "jjdevhub-dir-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(signing);
            Directory.CreateDirectory(encryption);
            try
            {
                var environment = new HostEnvironment("Production");
                IConfiguration configuration = Config(
                [
                    ("Identity:SigningKeyPath", signing),
                    ("Identity:EncryptionKeyPath", encryption),
                ]);

                InvalidOperationException exception = Should.Throw<InvalidOperationException>(
                    () => SigningKeys.Describe(environment, configuration));
                exception.Message.ShouldContain("katalogiem");
            }
            finally
            {
                Directory.Delete(signing);
                Directory.Delete(encryption);
            }
        }

        [Fact]
        public void Ephemeral_keys_outside_development_fail()
        {
            var environment = new HostEnvironment("Production");
            IConfiguration configuration = Config([("Identity:EphemeralKeys", "true")]);

            InvalidOperationException exception = Should.Throw<InvalidOperationException>(
                () => SigningKeys.Describe(environment, configuration));
            exception.Message.ShouldContain("efemeryczny");
        }

        [Fact]
        public void Ephemeral_keys_in_development_are_allowed()
        {
            var environment = new HostEnvironment("Development");
            IConfiguration configuration = Config([("Identity:EphemeralKeys", "true")]);

            SigningKeys.Decision decision = SigningKeys.Describe(environment, configuration);

            decision.Ephemeral.ShouldBeTrue();
        }

        [Fact]
        public void Development_without_key_material_fails()
        {
            string? signing = Environment.GetEnvironmentVariable("IDENTITY_SIGNING_KEY_PATH");
            string? encryption = Environment.GetEnvironmentVariable("IDENTITY_ENCRYPTION_KEY_PATH");
            Environment.SetEnvironmentVariable("IDENTITY_SIGNING_KEY_PATH", null);
            Environment.SetEnvironmentVariable("IDENTITY_ENCRYPTION_KEY_PATH", null);
            try
            {
                var environment = new HostEnvironment("Development");
                IConfiguration configuration = Config([]);
                Should.Throw<InvalidOperationException>(() => SigningKeys.Describe(environment, configuration));
            }
            finally
            {
                Environment.SetEnvironmentVariable("IDENTITY_SIGNING_KEY_PATH", signing);
                Environment.SetEnvironmentVariable("IDENTITY_ENCRYPTION_KEY_PATH", encryption);
            }
        }

        [Fact]
        public void Development_pem_in_configuration_loads()
        {
            var environment = new HostEnvironment("Development");
            IConfiguration configuration = Config(
            [
                ("Identity:SigningKeyPem", Pem()),
                ("Identity:EncryptionKeyPem", Pem()),
            ]);

            SigningKeys.Decision decision = SigningKeys.Describe(environment, configuration);

            decision.Ephemeral.ShouldBeFalse();
        }

        [Fact]
        public void Owner_only_file_loads_outside_development()
        {
            string signing = WritePem(UnixFileMode.UserRead | UnixFileMode.UserWrite);
            string encryption = WritePem(UnixFileMode.UserRead | UnixFileMode.UserWrite);
            try
            {
                var environment = new HostEnvironment("Production");
                IConfiguration configuration = Config(
                [
                    ("Identity:SigningKeyPath", signing),
                    ("Identity:EncryptionKeyPath", encryption),
                ]);

                SigningKeys.Decision decision = SigningKeys.Describe(environment, configuration);

                decision.Ephemeral.ShouldBeFalse();
            }
            finally
            {
                File.Delete(signing);
                File.Delete(encryption);
            }
        }

        [Fact]
        public void Broad_mode_is_rejected_on_linux()
        {
            if (!OperatingSystem.IsLinux())
            {
                Assert.Skip("tryb pliku jest na Linuksie");
            }

            UnixFileMode broad = UnixFileMode.UserRead
                | UnixFileMode.UserWrite
                | UnixFileMode.GroupRead
                | UnixFileMode.OtherRead;
            string signing = WritePem(broad);
            string encryption = WritePem(broad);
            try
            {
                var environment = new HostEnvironment("Production");
                IConfiguration configuration = Config(
                [
                    ("Identity:SigningKeyPath", signing),
                    ("Identity:EncryptionKeyPath", encryption),
                ]);

                Should.Throw<InvalidOperationException>(() => SigningKeys.Describe(environment, configuration));
            }
            finally
            {
                File.Delete(signing);
                File.Delete(encryption);
            }
        }

        private static IConfiguration Config((string Key, string? Value)[] values)
        {
            var settings = new Dictionary<string, string?>();
            foreach ((string key, string? value) in values)
            {
                settings[key] = value;
            }

            return new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        }

        private static string Pem()
        {
            using var rsa = RSA.Create(2048);
            return rsa.ExportPkcs8PrivateKeyPem();
        }

        private static string WritePem(UnixFileMode mode)
        {
            string path = Path.Combine(Path.GetTempPath(), "jjdevhub-key-" + Guid.NewGuid().ToString("N") + ".pem");
            File.WriteAllText(path, Pem());
            if (OperatingSystem.IsLinux())
            {
                File.SetUnixFileMode(path, mode);
            }

            return path;
        }

        private sealed class HostEnvironment(string name) : IHostEnvironment
        {
            public string EnvironmentName { get; set; } = name;

            public string ApplicationName { get; set; } = "Identity.Api";

            public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

            public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        }
    }
}