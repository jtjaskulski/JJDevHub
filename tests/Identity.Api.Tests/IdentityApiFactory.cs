using System.Security.Cryptography;

using Identity.Application.Ports;
using Identity.Domain;

using JJDevHub.Audit;
using JJDevHub.Testing;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Identity.Api.Tests
{
    public sealed class IdentityApiFactory : WebApplicationFactory<Program>
    {
        private const string DeadConnection = "Host=127.0.0.1;Port=1;Database=identity_write;Username=identity;Password=identity";

        private readonly string _environment;

        private readonly bool _development;

        private readonly string? _signingPath;

        private readonly string? _encryptionPath;

        private readonly MemoryAccounts _accounts = new();

        private readonly MemoryInvites _invites = new();

        public IdentityApiFactory(string environment = "Development")
        {
            _environment = environment;
            _development = string.Equals(environment, "Development", StringComparison.Ordinal);
            if (!_development)
            {
                _signingPath = WriteKey();
                _encryptionPath = WriteKey();
            }
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting(WebHostDefaults.EnvironmentKey, _environment);
            builder.UseSetting("ConnectionStrings:identity-write", DeadConnection);
            builder.UseSetting("Identity:MigrateOnStartup", "false");
            builder.UseSetting("Identity:SeedClients", "false");
            builder.UseSetting("Auth:Authority", JwksStub.Shared.Authority);
            builder.UseSetting("Identity:EphemeralKeys", _development ? "true" : "false");
            if (_signingPath is not null && _encryptionPath is not null)
            {
                builder.UseSetting("Identity:SigningKeyPath", _signingPath);
                builder.UseSetting("Identity:EncryptionKeyPath", _encryptionPath);
            }

            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                var settings = new Dictionary<string, string?>
                {
                    ["ConnectionStrings:identity-write"] = DeadConnection,
                    ["Identity:MigrateOnStartup"] = "false",
                    ["Identity:SeedClients"] = "false",
                    ["Auth:Authority"] = JwksStub.Shared.Authority,
                    ["Identity:EphemeralKeys"] = _development ? "true" : "false",
                };
                if (_signingPath is not null && _encryptionPath is not null)
                {
                    settings["Identity:SigningKeyPath"] = _signingPath;
                    settings["Identity:EncryptionKeyPath"] = _encryptionPath;
                }

                configuration.AddInMemoryCollection(settings);
            });
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IAccountRepository>();
                services.AddSingleton<IAccountRepository>(_accounts);
                services.RemoveAll<IInviteRepository>();
                services.AddSingleton<IInviteRepository>(_invites);
                services.RemoveAll<IUnitOfWork>();
                services.AddSingleton<IUnitOfWork>(new MemoryUnitOfWork(_invites));
                services.RemoveAll<IAuditLog>();
                services.AddSingleton<IAuditLog>(new MemoryAudit());
            });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Delete(_signingPath);
                Delete(_encryptionPath);
            }

            base.Dispose(disposing);
        }

        private static string WriteKey()
        {
            string path = Path.Combine(Path.GetTempPath(), "jjdevhub-" + Guid.NewGuid().ToString("N") + ".pem");
            using var rsa = RSA.Create(2048);
            File.WriteAllText(path, rsa.ExportPkcs8PrivateKeyPem());
            if (OperatingSystem.IsLinux())
            {
                File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }

            return path;
        }

        private static void Delete(string? path)
        {
            if (path is null || !File.Exists(path))
            {
                return;
            }

            File.Delete(path);
        }

        private sealed class MemoryAccounts : IAccountRepository
        {
            public Task AddAsync(Account account, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return Task.CompletedTask;
            }

            public Task<Account?> FindOwnerAsync(CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return Task.FromResult<Account?>(null);
            }

            public Task<Account?> FindByEmailAsync(string email, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return Task.FromResult<Account?>(null);
            }

            public Task<Account?> FindByIdAsync(Guid id, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return Task.FromResult<Account?>(null);
            }
        }

        private sealed class MemoryInvites : IInviteRepository
        {
            private readonly List<Invite> _pending = [];

            public Task AddAsync(Invite invite, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                _pending.Add(invite);
                return Task.CompletedTask;
            }

            public void Commit()
            {
                _pending.Clear();
            }
        }

        private sealed class MemoryUnitOfWork(MemoryInvites invites) : IUnitOfWork
        {
            public Task SaveChangesAsync(CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                invites.Commit();
                return Task.CompletedTask;
            }
        }
    }
}