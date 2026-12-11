using System.Globalization;
using System.Net;
using System.Text;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Learning.Infrastructure.Health
{
    public sealed partial class ProbeHost(
        HealthCheckService checks,
        ILogger<ProbeHost> logger,
        string prefix) : BackgroundService
    {
        public const int DefaultPort = 8080;

        private const int Ok = 200;

        private const int NotFound = 404;

        private const int Unavailable = 503;

        private readonly TaskCompletionSource _listening = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public static ProbeHost Create(IServiceProvider serviceProvider, IConfiguration configuration)
        {
            return new ProbeHost(
                serviceProvider.GetRequiredService<HealthCheckService>(),
                serviceProvider.GetRequiredService<ILogger<ProbeHost>>(),
                Prefix(configuration));
        }

        public static string Prefix(IConfiguration configuration)
        {
            bool inContainer = configuration.GetValue("DOTNET_RUNNING_IN_CONTAINER", false);
            int port = inContainer
                ? FirstPort(configuration["ASPNETCORE_HTTP_PORTS"])
                : configuration.GetValue("HEALTH_PORT", DefaultPort);
            if (port is < 1 or > 65535)
            {
                throw new InvalidOperationException(inContainer ? "Zły ASPNETCORE_HTTP_PORTS." : "Zły HEALTH_PORT.");
            }

            string host = inContainer ? "+" : "127.0.0.1";
            return $"http://{host}:{port.ToString(CultureInfo.InvariantCulture)}/";
        }

        public override async Task StartAsync(CancellationToken cancellationToken)
        {
            await base.StartAsync(cancellationToken);
            await _listening.Task.WaitAsync(cancellationToken);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var listener = new HttpListener();
            try
            {
                listener.Prefixes.Add(prefix);
                listener.Start();
                _listening.TrySetResult();
                while (!stoppingToken.IsCancellationRequested)
                {
                    HttpListenerContext? context = await WaitAsync(listener, stoppingToken);
                    if (context is null)
                    {
                        break;
                    }

                    await RespondAsync(context, stoppingToken);
                }
            }
            catch (Exception exception)
            {
                _listening.TrySetException(exception);
                throw;
            }
            finally
            {
                listener.Close();
            }
        }

        private async Task<HttpListenerContext?> WaitAsync(HttpListener listener, CancellationToken stoppingToken)
        {
            Task<HttpListenerContext> next = listener.GetContextAsync();
            Task cancel = Task.Delay(Timeout.Infinite, stoppingToken);
            Task finished = await Task.WhenAny(next, cancel);
            if (finished != next)
            {
                listener.Stop();
                await ObserveAsync(next);
                return null;
            }

            return await next;
        }

        private async Task ObserveAsync(Task<HttpListenerContext> next)
        {
            try
            {
                await next;
            }
            catch (Exception exception) when (exception is HttpListenerException or ObjectDisposedException or InvalidOperationException)
            {
                LogProbeStopped(logger, exception);
            }
        }

        private async Task RespondAsync(HttpListenerContext context, CancellationToken cancellationToken)
        {
            HttpListenerResponse response = context.Response;
            try
            {
                if (!TryMap(context.Request, out bool live))
                {
                    response.StatusCode = NotFound;
                    return;
                }

                HealthReport report = live
                    ? await checks.CheckHealthAsync(static registration => registration.Tags.Contains(LearningHealthChecks.LiveTag), cancellationToken)
                    : await checks.CheckHealthAsync(cancellationToken);
                response.StatusCode = report.Status == HealthStatus.Unhealthy ? Unavailable : Ok;
                response.ContentType = "text/plain";
                byte[] body = Encoding.UTF8.GetBytes(report.Status.ToString());
                await response.OutputStream.WriteAsync(body, cancellationToken);
            }
            finally
            {
                response.Close();
            }
        }

        private static bool TryMap(HttpListenerRequest request, out bool live)
        {
            live = false;
            if (!string.Equals(request.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string path = request.Url?.AbsolutePath ?? string.Empty;
            if (string.Equals(path, "/health/live", StringComparison.Ordinal))
            {
                live = true;
                return true;
            }

            return string.Equals(path, "/health/ready", StringComparison.Ordinal);
        }

        private static int FirstPort(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return DefaultPort;
            }

            string first = value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)[0];
            if (!int.TryParse(first, NumberStyles.None, CultureInfo.InvariantCulture, out int port))
            {
                throw new InvalidOperationException("Zły ASPNETCORE_HTTP_PORTS.");
            }

            return port;
        }

        [LoggerMessage(Level = LogLevel.Debug, Message = "Probe kończy nasłuch.")]
        private static partial void LogProbeStopped(ILogger logger, Exception exception);
    }
}