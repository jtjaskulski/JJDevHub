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

        private readonly MemoryRegistrations _registrations = new();

        private readonly MemoryOutbox _outbox = new();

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
                services.RemoveAll<IRegistrationRepository>();
                services.AddSingleton<IRegistrationRepository>(_registrations);
                services.RemoveAll<IOutbox>();
                services.AddSingleton<IOutbox>(_outbox);
                services.RemoveAll<IUnitOfWork>();
                services.AddSingleton<IUnitOfWork>(new MemoryUnitOfWork(_accounts, _invites, _registrations));
                services.RemoveAll<IAuditLog>();
                services.AddSingleton<IAuditLog>(new MemoryAudit());
            });
        }

        public void SeedInvite(Invite invite)
        {
            _invites.Seed(invite);
        }

        public void SeedAccount(Account account)
        {
            _accounts.Seed(account);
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
            private readonly List<Account> _committed = [];

            private Account? _pending;

            public Task AddAsync(Account account, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                _pending = account;
                return Task.CompletedTask;
            }

            public Task<Account?> FindOwnerAsync(CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Account? owner = null;
                foreach (Account account in _committed)
                {
                    if (account.Role == Account.Owner)
                    {
                        owner = account;
                    }
                }

                return Task.FromResult(owner);
            }

            public Task<Account?> FindByEmailAsync(string email, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string normalized = Account.NormalizeEmail(email);
                Account? found = null;
                foreach (Account account in _committed)
                {
                    if (account.Email == normalized)
                    {
                        found = account;
                    }
                }

                return Task.FromResult(found);
            }

            public Task<Account?> FindByIdAsync(Guid id, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Account? found = null;
                foreach (Account account in _committed)
                {
                    if (account.Id == id)
                    {
                        found = account;
                    }
                }

                return Task.FromResult(found);
            }

            public void Seed(Account account)
            {
                _committed.Add(account);
            }

            public void Commit()
            {
                if (_pending is null)
                {
                    return;
                }

                _committed.Add(_pending);
                _pending = null;
            }
        }

        private sealed class MemoryInvites : IInviteRepository
        {
            private readonly List<Invite> _committed = [];

            private readonly List<Invite> _pending = [];

            public Task AddAsync(Invite invite, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                _pending.Add(invite);
                return Task.CompletedTask;
            }

            public Task<Invite?> FindByCodeAsync(string code, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Invite? found = null;
                foreach (Invite invite in _committed)
                {
                    if (invite.Code == code)
                    {
                        found = invite;
                    }
                }

                return Task.FromResult(found);
            }

            public void Seed(Invite invite)
            {
                _committed.Add(invite);
            }

            public void Commit()
            {
                _committed.AddRange(_pending);
                _pending.Clear();
            }
        }

        private sealed class MemoryRegistrations : IRegistrationRepository
        {
            private readonly List<RegistrationSaga> _committed = [];

            private readonly List<RegistrationSaga> _pending = [];

            public Task AddAsync(RegistrationSaga saga, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                _pending.Add(saga);
                return Task.CompletedTask;
            }

            public Task<RegistrationSaga?> FindAsync(Guid id, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                RegistrationSaga? found = null;
                foreach (RegistrationSaga saga in _committed)
                {
                    if (saga.Id == id)
                    {
                        found = saga;
                    }
                }

                return Task.FromResult(found);
            }

            public Task<IReadOnlyList<RegistrationSaga>> ListWaitingBeforeAsync(
                DateTimeOffset cutoff,
                CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var due = new List<RegistrationSaga>();
                foreach (RegistrationSaga saga in _committed)
                {
                    if (saga.State == RegistrationState.WaitingForLearning && saga.RequestedAt <= cutoff)
                    {
                        due.Add(saga);
                    }
                }

                return Task.FromResult<IReadOnlyList<RegistrationSaga>>(due);
            }

            public Task<IReadOnlyList<RegistrationSaga>> ListByStateAsync(
                RegistrationState state,
                CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var matched = new List<RegistrationSaga>();
                foreach (RegistrationSaga saga in _committed)
                {
                    if (saga.State == state)
                    {
                        matched.Add(saga);
                    }
                }

                return Task.FromResult<IReadOnlyList<RegistrationSaga>>(matched);
            }

            public void Commit()
            {
                _committed.AddRange(_pending);
                _pending.Clear();
            }
        }

        private sealed class MemoryOutbox : IOutbox
        {
            public Task EnqueueAsync(OutboxMessage message, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return Task.CompletedTask;
            }
        }

        private sealed class MemoryUnitOfWork(MemoryAccounts accounts, MemoryInvites invites, MemoryRegistrations registrations) : IUnitOfWork
        {
            public Task SaveChangesAsync(CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                accounts.Commit();
                invites.Commit();
                registrations.Commit();
                return Task.CompletedTask;
            }
        }
    }
}