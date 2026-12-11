using System.Net;
using System.Net.Http.Headers;
using System.Text;

using JJDevHub.Auth;
using JJDevHub.Testing;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Shouldly;

namespace JJDevHub.Gateway.Tests
{
    public sealed class GatewayAuthorizationTests
    {
        [Fact]
        public async Task Tampered_token_is_rejected_at_gateway()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var origin = CountingOrigin.Start();
            using JwksStub other = JwksStub.Start();
            await using var factory = new GatewayFactory(origin.Address);
            string token = other.Issue(
                AuthRules.Owner,
                "person",
                JwksStub.Shared.Authority,
                AuthRules.Audience,
                DateTimeOffset.UtcNow.AddMinutes(15));
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Call(HttpMethod.Post, "/learning/courses", token), cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            origin.Count.ShouldBe(0);
        }

        [Fact]
        public async Task Valid_token_is_forwarded()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var origin = CountingOrigin.Start();
            await using var factory = new GatewayFactory(origin.Address);
            string token = JwksStub.Shared.Issue(AuthRules.Owner, "owner-1");
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Call(HttpMethod.Post, "/learning/courses", token), cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            origin.Count.ShouldBe(1);
        }

        [Fact]
        public async Task Missing_token_on_learning_post_does_not_reach_learning()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var origin = CountingOrigin.Start();
            await using var factory = new GatewayFactory(origin.Address);
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Call(HttpMethod.Post, "/learning/courses", null), cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            origin.Count.ShouldBe(0);
        }

        [Fact]
        public async Task Missing_token_on_learning_get_is_forwarded()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var origin = CountingOrigin.Start();
            await using var factory = new GatewayFactory(origin.Address);
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Call(HttpMethod.Get, "/learning/lessons/intro", null), cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            origin.Count.ShouldBe(1);
        }

        [Fact]
        public async Task Tampered_token_on_get_does_not_reach_learning()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var origin = CountingOrigin.Start();
            using JwksStub other = JwksStub.Start();
            await using var factory = new GatewayFactory(origin.Address);
            string token = other.Issue(
                AuthRules.Student,
                "student-1",
                JwksStub.Shared.Authority,
                AuthRules.Audience,
                DateTimeOffset.UtcNow.AddMinutes(15));
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Call(HttpMethod.Get, "/learning/lessons/intro", token), cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            origin.Count.ShouldBe(0);
        }

        [Fact]
        public async Task Completion_without_token_is_forwarded()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var origin = CountingOrigin.Start();
            await using var factory = new GatewayFactory(origin.Address);
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                Call(HttpMethod.Post, "/learning/lessons/intro/completion", null),
                cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            origin.Count.ShouldBe(1);
            origin.LastPath.ShouldBe("/lessons/intro/completion");
        }

        [Fact]
        public async Task Student_token_on_catalog_write_is_forwarded()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var origin = CountingOrigin.Start();
            await using var factory = new GatewayFactory(origin.Address);
            string token = JwksStub.Shared.Issue(AuthRules.Student, "student-1");
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Call(HttpMethod.Post, "/learning/courses", token), cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            origin.Count.ShouldBe(1);
        }

        [Fact]
        public async Task Endpoints_require_named_policy_or_anonymous()
        {
            await using var factory = new GatewayFactory("http://127.0.0.1:1");
            EndpointDataSource source = factory.Services.GetRequiredService<EndpointDataSource>();
            var missing = new List<string>();
            foreach (Endpoint endpoint in source.Endpoints)
            {
                if (endpoint is not RouteEndpoint route)
                {
                    continue;
                }

                if (HasAnonymous(route) || HasPolicy(route))
                {
                    continue;
                }

                missing.Add(route.RoutePattern.RawText ?? route.DisplayName ?? "?");
            }

            missing.ShouldBeEmpty();
        }

        [Fact]
        public async Task Gateway_appsettings_has_no_private_key()
        {
            await using var factory = new GatewayFactory("http://127.0.0.1:1");
            IHostEnvironment environment = factory.Services.GetRequiredService<IHostEnvironment>();
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            string text = await File.ReadAllTextAsync(Path.Combine(environment.ContentRootPath, "appsettings.json"), cancellationToken);

            text.Contains("PRIVATE KEY", StringComparison.Ordinal).ShouldBeFalse();
            text.Contains("identity-signing.pem", StringComparison.Ordinal).ShouldBeFalse();
            text.Contains("\"/learning\"", StringComparison.Ordinal).ShouldBeTrue();
        }

        private static bool HasAnonymous(RouteEndpoint route)
        {
            foreach (object metadata in route.Metadata)
            {
                if (metadata is IAllowAnonymous)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasPolicy(RouteEndpoint route)
        {
            foreach (object metadata in route.Metadata)
            {
                if (metadata is IAuthorizeData authorize && !string.IsNullOrWhiteSpace(authorize.Policy))
                {
                    return true;
                }
            }

            return false;
        }

        private static HttpRequestMessage Call(HttpMethod method, string path, string? token)
        {
            var request = new HttpRequestMessage(method, path);
            if (token is not null)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            if (method == HttpMethod.Post || method == HttpMethod.Put)
            {
                request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
            }

            return request;
        }

        private sealed class GatewayFactory(string origin) : WebApplicationFactory<Program>
        {
            protected override void ConfigureWebHost(IWebHostBuilder builder)
            {
                builder.UseSetting("Auth:Authority", JwksStub.Shared.Authority);
                builder.UseSetting(
                    "ReverseProxy:Clusters:learning:Destinations:destination:Address",
                    origin);
            }
        }
    }
}