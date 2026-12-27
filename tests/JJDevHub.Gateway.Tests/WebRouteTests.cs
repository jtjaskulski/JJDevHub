using System.Net;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

using Shouldly;

namespace JJDevHub.Gateway.Tests
{
    public sealed class WebRouteTests
    {
        [Fact]
        public async Task Public_page_is_forwarded_to_web()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var origin = CountingOrigin.Start();
            await using var factory = new WebFactory(origin.Address);
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.GetAsync("/pl", cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            origin.Count.ShouldBe(1);
        }

        private sealed class WebFactory(string origin) : WebApplicationFactory<Program>
        {
            protected override void ConfigureWebHost(IWebHostBuilder builder)
            {
                builder.UseSetting("Auth:Authority", "http://127.0.0.1:1");
                builder.UseSetting(
                    "ReverseProxy:Clusters:web:Destinations:destination:Address",
                    origin);
            }
        }
    }
}
