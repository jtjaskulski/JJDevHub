using System.Net;

using Shouldly;

namespace JJDevHub.Gateway.Tests
{
    public sealed class HardeningHeaderTests
    {
        [Fact]
        public async Task Versions_response_carries_hardening_headers()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new HardeningGatewayFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.GetAsync("/versions", cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            response.Headers.GetValues("X-Content-Type-Options").Single().ShouldBe("nosniff");
            response.Headers.GetValues("X-Frame-Options").Single().ShouldBe("DENY");
            response.Headers.GetValues("Referrer-Policy").Single().ShouldBe("no-referrer");
            response.Headers.GetValues("Strict-Transport-Security").Single().ShouldBe("max-age=15552000");
            response.Headers.Contains("Server").ShouldBeFalse();
        }
    }
}