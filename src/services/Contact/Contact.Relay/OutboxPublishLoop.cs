using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Contact.Relay
{
    public sealed class OutboxPublishLoop(
        ContactOutboxPublisher publisher,
        ILogger<OutboxPublishLoop> logger,
        TimeSpan pollInterval) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(pollInterval);
            while (!stoppingToken.IsCancellationRequested)
            {
                int published = await PublishAsync(stoppingToken);
                if (published > 0)
                {
                    continue;
                }

                try
                {
                    if (!await timer.WaitForNextTickAsync(stoppingToken))
                    {
                        break;
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }

        private async Task<int> PublishAsync(CancellationToken stoppingToken)
        {
            try
            {
                return await publisher.PublishOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return 0;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Pętla outboxa kontaktu nie doszła.");
                return 0;
            }
        }
    }
}