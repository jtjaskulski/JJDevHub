using System.Net;
using System.Net.Http.Headers;
using System.Text;

using JJDevHub.Auth;
using JJDevHub.Testing;

using Shouldly;

namespace JJDevHub.Gateway.Tests
{
    public sealed class AssistantRateLimitTests
    {
        [Fact]
        public async Task Eleventh_request_for_the_same_subject_returns_429()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var origin = CountingOrigin.Start();
            await using var factory = new HardeningGatewayFactory(learningOrigin: origin.Address);
            using HttpClient client = factory.CreateClient();
            string token = JwksStub.Shared.Issue(AuthRules.Student, "student-a");

            for (int sent = 0; sent < 10; sent++)
            {
                using HttpResponseMessage response = await client.SendAsync(Ask(token), cancellationToken);
                response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            }

            using HttpResponseMessage limited = await client.SendAsync(Ask(token), cancellationToken);

            limited.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
            limited.Headers.Contains("Retry-After").ShouldBeTrue();
            origin.Count.ShouldBe(10);
        }

        [Fact]
        public async Task Another_subject_has_its_own_bucket()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var origin = CountingOrigin.Start();
            await using var factory = new HardeningGatewayFactory(learningOrigin: origin.Address);
            using HttpClient client = factory.CreateClient();
            string first = JwksStub.Shared.Issue(AuthRules.Student, "student-a");
            string second = JwksStub.Shared.Issue(AuthRules.Student, "student-b");

            for (int sent = 0; sent < 10; sent++)
            {
                using HttpResponseMessage response = await client.SendAsync(Ask(first), cancellationToken);
                response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            }

            using HttpResponseMessage other = await client.SendAsync(Ask(second), cancellationToken);

            other.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            origin.Count.ShouldBe(11);
        }

        [Fact]
        public async Task Forwarded_for_does_not_reset_the_assistant_bucket()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var origin = CountingOrigin.Start();
            await using var factory = new HardeningGatewayFactory(learningOrigin: origin.Address);
            using HttpClient client = factory.CreateClient();
            string token = JwksStub.Shared.Issue(AuthRules.Student, "student-a");

            for (int sent = 0; sent < 10; sent++)
            {
                using HttpResponseMessage response = await client.SendAsync(Ask(token, "203.0.113.8"), cancellationToken);
                response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            }

            using HttpResponseMessage limited = await client.SendAsync(Ask(token, "198.51.100.20"), cancellationToken);

            limited.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
            origin.Count.ShouldBe(10);
        }

        [Fact]
        public async Task Missing_token_stays_unauthorized()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var origin = CountingOrigin.Start();
            await using var factory = new HardeningGatewayFactory(learningOrigin: origin.Address);
            using HttpClient client = factory.CreateClient();

            for (int sent = 0; sent < 11; sent++)
            {
                using HttpResponseMessage response = await client.SendAsync(Ask(null), cancellationToken);
                response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            }

            origin.Count.ShouldBe(0);
        }

        private static HttpRequestMessage Ask(string? token, string? forwardedFor = null)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/learning/assistant/ask");
            request.Content = new StringContent(
                "{\"courseSlug\":\"kurs\",\"question\":\"co\"}",
                Encoding.UTF8,
                "application/json");
            if (token is not null)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            if (forwardedFor is not null)
            {
                request.Headers.TryAddWithoutValidation("X-Forwarded-For", forwardedFor);
            }

            return request;
        }
    }
}
