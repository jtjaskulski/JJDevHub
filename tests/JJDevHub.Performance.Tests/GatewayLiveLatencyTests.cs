using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

using Shouldly;

namespace JJDevHub.Performance.Tests
{
    [Collection(nameof(PerformanceCollection))]
    public sealed class GatewayLiveLatencyTests
    {
        private const int Warmup = 10;

        private const int Measured = 200;

        private const int Concurrency = 20;

        private const long ThresholdMilliseconds = 100;

        [Fact]
        [Trait("Category", "Performance")]
        public async Task Gateway_live_p95_is_under_threshold()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new GatewayFactory();
            using HttpClient client = factory.CreateClient();

            (long p95, int samples) = await Probe.MeasureAsync(
                token => client.GetAsync("/health/live", token),
                Warmup,
                Measured,
                Concurrency,
                cancellationToken);

            Console.WriteLine($"p95 gateway-live {p95}");
            samples.ShouldBe(Measured);
            Probe.IsUnder(p95, ThresholdMilliseconds).ShouldBeTrue($"p95 {p95}");
        }

        private sealed class GatewayFactory : WebApplicationFactory<Program>
        {
            protected override void ConfigureWebHost(IWebHostBuilder builder)
            {
                builder.ConfigureLogging(logging => logging.ClearProviders());
                builder.ConfigureAppConfiguration((_, configuration) =>
                {
                    configuration.AddInMemoryCollection(NeighborOverrides());
                });
            }

            private static Dictionary<string, string?> NeighborOverrides()
            {
                const string closed = "http://127.0.0.1:1";

                return new Dictionary<string, string?>
                {
                    ["SERVICE_VERSION"] = "gateway-v0.1.0",
                    ["ReverseProxy:Clusters:identity:Destinations:destination:Address"] = closed,
                    ["ReverseProxy:Clusters:news:Destinations:destination:Address"] = closed,
                    ["ReverseProxy:Clusters:learning:Destinations:destination:Address"] = closed,
                    ["ReverseProxy:Clusters:cv:Destinations:destination:Address"] = closed,
                    ["ReverseProxy:Clusters:contact:Destinations:destination:Address"] = closed,
                    ["ReverseProxy:Clusters:web:Destinations:destination:Address"] = closed,
                };
            }
        }
    }
}