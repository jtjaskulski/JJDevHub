using System.Net;
using System.Net.Http.Headers;

using Shouldly;

namespace JJDevHub.Gateway.Tests
{
    public sealed class RequestSizeTests
    {
        [Fact]
        public async Task Body_of_two_megabytes_returns_413()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new HardeningGatewayFactory();
            using HttpClient client = factory.CreateClient();
            using HttpRequestMessage request = Post(2 * 1024 * 1024);

            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.RequestEntityTooLarge);
        }

        [Fact]
        public async Task Body_of_one_megabyte_is_not_rejected_for_size()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new HardeningGatewayFactory();
            using HttpClient client = factory.CreateClient();
            using HttpRequestMessage request = Post(1024 * 1024);

            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);

            response.StatusCode.ShouldNotBe(HttpStatusCode.RequestEntityTooLarge);
        }

        private static HttpRequestMessage Post(int bytes)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/versions");
            request.Content = new ByteArrayContent(new byte[bytes]);
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
            return request;
        }
    }
}