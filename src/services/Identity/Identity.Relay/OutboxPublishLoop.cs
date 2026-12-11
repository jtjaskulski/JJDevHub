using Identity.Infrastructure.Messaging;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Identity.Relay
{
    public sealed class OutboxPublishLoop(
        IdentityOutboxPublisher publisher,
        ILogger<OutboxPublishLoop> logger,
        TimeSpan pollInterval) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                int published = 0;
                try
                {
                    published = await publisher.PublishOnceAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    logger.LogError(exception, "Pętla outboxa rejestracji nie doszła.");
                }

                if (published > 0)
                {
                    continue;
                }

                try
                {
                    await Task.Delay(pollInterval, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }
}
