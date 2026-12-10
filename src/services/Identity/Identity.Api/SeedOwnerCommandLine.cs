using Identity.Application.UseCases.Commands;
using Identity.Application.UseCases.Handlers;

using JJDevHub.Shared.Kernel;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Identity.Api
{
    public static class SeedOwnerCommandLine
    {
        public static async Task<int> RunAsync(
            IOwnerEnvironment environment,
            IServiceProvider services,
            ILogger logger,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(environment);
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(logger);
            OwnerCredential? credentials = environment.Read();
            if (credentials is null)
            {
                logger.LogError("Brak OWNER_EMAIL albo OWNER_PASSWORD.");
                return 1;
            }

            await using AsyncServiceScope scope = services.CreateAsyncScope();
            SeedOwnerHandler handler = scope.ServiceProvider.GetRequiredService<SeedOwnerHandler>();
            Result result = await handler.HandleAsync(
                new SeedOwnerCommand(credentials.Email, credentials.Password),
                cancellationToken);
            if (!result.IsSuccess)
            {
                logger.LogError("Seed właściciela odrzucony. {Code}", result.Error.Code);
                return 1;
            }

            return 0;
        }
    }
}