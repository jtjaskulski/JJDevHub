using System.Text.Json;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Shouldly;

namespace JJDevHub.Gateway.Tests
{
    public sealed class ClusterAddressTests
    {
        [Fact]
        public async Task Cluster_addresses_use_container_port()
        {
            await using var factory = new WebApplicationFactory<Program>();
            IHostEnvironment environment = factory.Services.GetRequiredService<IHostEnvironment>();
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            string text = await File.ReadAllTextAsync(
                Path.Combine(environment.ContentRootPath, "appsettings.json"),
                cancellationToken);
            using JsonDocument document = JsonDocument.Parse(text);
            JsonElement clusters = document.RootElement.GetProperty("ReverseProxy").GetProperty("Clusters");

            Address(clusters, "identity").ShouldBe("http://identity:8080");
            Address(clusters, "news").ShouldBe("http://news:8080");
            Address(clusters, "learning").ShouldBe("http://learning:8080");
            Address(clusters, "cv").ShouldBe("http://cv:8080");
            Address(clusters, "contact").ShouldBe("http://contact:8080");
            Address(clusters, "web").ShouldBe("http://web:8080");
        }

        private static string Address(JsonElement clusters, string name)
        {
            return clusters
                .GetProperty(name)
                .GetProperty("Destinations")
                .GetProperty("destination")
                .GetProperty("Address")
                .GetString() ?? "";
        }
    }
}