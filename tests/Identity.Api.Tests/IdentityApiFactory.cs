using Identity.Application.Ports;
using Identity.Domain;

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
        private readonly bool _writesEnabled;

        private readonly string _environment;

        private readonly MemoryAccounts _accounts = new();

        private readonly MemoryInvites _invites = new();

        public IdentityApiFactory(bool writesEnabled = true, string environment = "Development")
        {
            _writesEnabled = writesEnabled;
            _environment = environment;
            Environment.SetEnvironmentVariable(
                "ConnectionStrings__identity-write",
                "Host=127.0.0.1;Port=1;Database=identity_write;Username=identity;Password=identity");
            Environment.SetEnvironmentVariable("Identity__MigrateOnStartup", "false");
            Environment.SetEnvironmentVariable("Identity__WritesEnabled", writesEnabled ? "true" : "false");
            Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", environment);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting(WebHostDefaults.EnvironmentKey, _environment);
            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:identity-write"] = "Host=127.0.0.1;Port=1;Database=identity_write;Username=identity;Password=identity",
                    ["Identity:MigrateOnStartup"] = "false",
                    ["Identity:WritesEnabled"] = _writesEnabled ? "true" : "false",
                });
            });
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IAccountRepository>();
                services.AddSingleton<IAccountRepository>(_accounts);
                services.RemoveAll<IInviteRepository>();
                services.AddSingleton<IInviteRepository>(_invites);
                services.RemoveAll<IUnitOfWork>();
                services.AddSingleton<IUnitOfWork>(new MemoryUnitOfWork(_invites));
            });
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