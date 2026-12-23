using System.Net;

using Microsoft.AspNetCore.Hosting;

using Shouldly;

namespace Contact.Api.Tests
{
    public sealed class VersionTests
    {
        [Fact]
        public async Task Version_returns_the_service_tag()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory()
                .WithWebHostBuilder(builder => builder.UseSetting("SERVICE_VERSION", "contact-v0.1.0"));
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.GetAsync("/version", cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            body.ShouldBe("contact-v0.1.0");
        }
    }
}
