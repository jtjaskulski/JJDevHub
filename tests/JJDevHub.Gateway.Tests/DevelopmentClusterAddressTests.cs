using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Shouldly;

namespace JJDevHub.Gateway.Tests
{
    public sealed class DevelopmentClusterAddressTests
    {
        [Fact]
        public void Development_clusters_use_service_discovery_names()
        {
            using var factory = new WebApplicationFactory<Program>();
            IHostEnvironment environment = factory.Services.GetRequiredService<IHostEnvironment>();
            IConfiguration configuration = factory.Services.GetRequiredService<IConfiguration>();

            environment.IsDevelopment().ShouldBeTrue();
            Address(configuration, "identity").ShouldBe("https+http://identity");
            Address(configuration, "news").ShouldBe("https+http://news");
            Address(configuration, "learning").ShouldBe("https+http://learning");
            Address(configuration, "cv").ShouldBe("https+http://cv");
            Address(configuration, "contact").ShouldBe("https+http://contact");
            Address(configuration, "web").ShouldBe("https+http://web");
        }

        private static string Address(IConfiguration configuration, string cluster)
        {
            return configuration[$"ReverseProxy:Clusters:{cluster}:Destinations:destination:Address"] ?? "";
        }
    }
}
