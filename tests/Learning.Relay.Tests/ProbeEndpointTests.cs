using System.Globalization;
using System.Net;
using System.Net.Sockets;

using Learning.Infrastructure.Health;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging.Abstractions;

using Shouldly;

namespace Learning.Relay.Tests
{
    public sealed class ProbeEndpointTests
    {
        [Fact]
        public async Task Probe_rejects_other_paths()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            int port = FreePort();
            var services = new ServiceCollection();
            services.AddLogging();
            LearningHealthChecks.AddSelf(services);
            services.AddHealthChecks().AddCheck(
                LearningHealthChecks.WriteName,
                static () => new HealthCheckResult(
                    HealthStatus.Unhealthy,
                    exception: new InvalidOperationException("Password=learning;Host=127.0.0.1")),
                [LearningHealthChecks.ReadyTag]);
            await using ServiceProvider provider = services.BuildServiceProvider();
            var probe = new ProbeHost(
                provider.GetRequiredService<HealthCheckService>(),
                NullLogger<ProbeHost>.Instance,
                $"http://127.0.0.1:{port.ToString(CultureInfo.InvariantCulture)}/");
            await probe.StartAsync(cancellationToken);
            try
            {
                using var client = new HttpClient();
                string root = $"http://127.0.0.1:{port.ToString(CultureInfo.InvariantCulture)}";
                HttpResponseMessage other = await client.GetAsync(root + "/health", cancellationToken);
                HttpResponseMessage posted = await client.SendAsync(
                    new HttpRequestMessage(HttpMethod.Post, root + "/health/live"),
                    cancellationToken);
                HttpResponseMessage live = await client.GetAsync(root + "/health/live", cancellationToken);
                string liveBody = await live.Content.ReadAsStringAsync(cancellationToken);
                HttpResponseMessage ready = await client.GetAsync(root + "/health/ready", cancellationToken);
                string readyBody = await ready.Content.ReadAsStringAsync(cancellationToken);

                other.StatusCode.ShouldBe(HttpStatusCode.NotFound);
                posted.StatusCode.ShouldBe(HttpStatusCode.NotFound);
                live.StatusCode.ShouldBe(HttpStatusCode.OK);
                liveBody.ShouldBe("Healthy");
                liveBody.ShouldNotContain("Password=");
                ready.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
                readyBody.ShouldBe("Unhealthy");
                readyBody.ShouldNotContain("Password=");
                readyBody.ShouldNotContain("Host=");
            }
            finally
            {
                await probe.StopAsync(CancellationToken.None);
            }
        }

        private static int FreePort()
        {
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }
    }
}