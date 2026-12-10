using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using OpenIddict.Abstractions;

namespace Identity.Infrastructure.OpenIddict
{
    internal sealed class OpenIddictClientSeed(IServiceScopeFactory scopes, IConfiguration configuration) : IHostedService
    {
        public async Task StartAsync(CancellationToken cancellationToken)
        {
            if (!configuration.GetValue("Identity:SeedClients", true))
            {
                return;
            }

            await using AsyncServiceScope scope = scopes.CreateAsyncScope();
            IOpenIddictApplicationManager manager = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();
            await UpsertAsync(manager, IdentityClients.WebClient(), cancellationToken);
            await UpsertAsync(manager, IdentityClients.MobileClient(), cancellationToken);
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        private static async Task UpsertAsync(
            IOpenIddictApplicationManager manager,
            OpenIddictApplicationDescriptor descriptor,
            CancellationToken cancellationToken)
        {
            string? clientId = descriptor.ClientId;
            if (string.IsNullOrWhiteSpace(clientId))
            {
                throw new InvalidOperationException("Brak client id.");
            }

            object? existing = await manager.FindByClientIdAsync(clientId, cancellationToken);
            if (existing is null)
            {
                await manager.CreateAsync(descriptor, cancellationToken);
                return;
            }

            await manager.UpdateAsync(existing, descriptor, cancellationToken);
        }
    }
}