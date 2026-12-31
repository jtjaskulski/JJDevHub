using System.Net;
using System.Text;

using Shouldly;

namespace JJDevHub.Gateway.Tests
{
    public sealed class RateLimitTests
    {
        [Fact]
        public async Task Thirty_first_auth_request_returns_429()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var origin = CountingOrigin.Start();
            await using var factory = new HardeningGatewayFactory(origin.Address, 30);
            using HttpClient client = factory.CreateClient();

            for (int sent = 0; sent < 30; sent++)
            {
                using HttpRequestMessage request = Register();
                using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
                response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            }

            using HttpRequestMessage limitedRequest = Register();
            using HttpResponseMessage limited = await client.SendAsync(limitedRequest, cancellationToken);

            limited.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
            limited.Headers.Contains("Retry-After").ShouldBeTrue();
            origin.Count.ShouldBe(30);
        }

        [Fact]
        public async Task Thirty_first_account_login_request_returns_429()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var origin = CountingOrigin.Start();
            await using var factory = new HardeningGatewayFactory(origin.Address, 30);
            using HttpClient client = factory.CreateClient();

            for (int sent = 0; sent < 30; sent++)
            {
                using HttpRequestMessage request = AccountLogin();
                using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
                response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            }

            using HttpRequestMessage limitedRequest = AccountLogin();
            using HttpResponseMessage limited = await client.SendAsync(limitedRequest, cancellationToken);

            limited.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
            limited.Headers.Contains("Retry-After").ShouldBeTrue();
            origin.Count.ShouldBe(30);
        }

        [Fact]
        public async Task Thirty_first_connect_request_returns_429()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var origin = CountingOrigin.Start();
            await using var factory = new HardeningGatewayFactory(origin.Address, 30);
            using HttpClient client = factory.CreateClient();

            for (int sent = 0; sent < 30; sent++)
            {
                using HttpRequestMessage request = Connect();
                using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
                response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            }

            using HttpRequestMessage limitedRequest = Connect();
            using HttpResponseMessage limited = await client.SendAsync(limitedRequest, cancellationToken);

            limited.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
            limited.Headers.Contains("Retry-After").ShouldBeTrue();
            origin.Count.ShouldBe(30);
        }

        [Fact]
        public async Task Forwarded_for_off_loopback_does_not_open_a_new_bucket()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var origin = CountingOrigin.Start();
            await using var factory = new HardeningGatewayFactory(
                origin.Address,
                30,
                remoteIp: IPAddress.Parse("198.51.100.1"));
            using HttpClient client = factory.CreateClient();

            for (int sent = 0; sent < 30; sent++)
            {
                using HttpRequestMessage request = Register("203.0.113.10");
                using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
                response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            }

            using HttpRequestMessage limitedRequest = Register("198.51.100.20");
            using HttpResponseMessage limited = await client.SendAsync(limitedRequest, cancellationToken);

            limited.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
            origin.Count.ShouldBe(30);
        }

        [Fact]
        public async Task Forwarded_for_from_loopback_uses_the_appended_client()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var origin = CountingOrigin.Start();
            await using var factory = new HardeningGatewayFactory(
                origin.Address,
                30,
                remoteIp: IPAddress.Loopback);
            using HttpClient client = factory.CreateClient();

            for (int sent = 0; sent < 30; sent++)
            {
                using HttpRequestMessage request = Register("203.0.113.8, 203.0.113.9");
                using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
                response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            }

            using HttpRequestMessage limitedRequest = Register("203.0.113.8, 203.0.113.9");
            using HttpResponseMessage limited = await client.SendAsync(limitedRequest, cancellationToken);
            using HttpRequestMessage otherRequest = Register("203.0.113.8");
            using HttpResponseMessage other = await client.SendAsync(otherRequest, cancellationToken);

            limited.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
            other.StatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
            origin.Count.ShouldBe(31);
        }

        [Fact]
        public async Task Thirty_first_versions_request_is_not_limited()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new HardeningGatewayFactory(authPermitLimit: 30);
            using HttpClient client = factory.CreateClient();

            for (int sent = 0; sent < 31; sent++)
            {
                using HttpResponseMessage response = await client.GetAsync("/versions", cancellationToken);
                response.StatusCode.ShouldBe(HttpStatusCode.OK);
            }
        }

        [Fact]
        public async Task Registration_status_is_outside_the_auth_limit()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var origin = CountingOrigin.Start();
            await using var factory = new HardeningGatewayFactory(origin.Address, 30);
            using HttpClient client = factory.CreateClient();
            string path = "/identity/registrations/" + Guid.NewGuid().ToString("D");

            for (int sent = 0; sent < 31; sent++)
            {
                using HttpResponseMessage response = await client.GetAsync(path, cancellationToken);
                response.StatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
            }

            origin.Count.ShouldBe(31);
        }

        private static HttpRequestMessage Register(string? forwardedFor = null)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/identity/register");
            request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
            if (forwardedFor is not null)
            {
                request.Headers.TryAddWithoutValidation("X-Forwarded-For", forwardedFor);
            }

            return request;
        }

        private static HttpRequestMessage Connect()
        {
            return new HttpRequestMessage(HttpMethod.Get, "/connect/authorize");
        }

        private static HttpRequestMessage AccountLogin()
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/identity/account/login");
            request.Content = new StringContent(
                "email=a&password=b&returnUrl=%2Fconnect%2Fauthorize",
                Encoding.UTF8,
                "application/x-www-form-urlencoded");
            return request;
        }
    }
}