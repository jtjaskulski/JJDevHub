using Identity.Infrastructure;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Identity.Relay
{
    public sealed class RegistrationTimeoutLoop(IServiceScopeFactory scopes, ILogger<RegistrationTimeoutLoop> logger) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await using AsyncServiceScope scope = scopes.CreateAsyncScope();
                    RegistrationTimeout timeout = scope.ServiceProvider.GetRequiredService<RegistrationTimeout>();
                    await timeout.SweepAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    logger.LogError(exception, "Obieg timeoutu rejestracji nie doszedł.");
                }

                try
                {
                    await Task.Delay(RegistrationTimeout.Interval, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }
}
