using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Identity.Api.Endpoints;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

namespace Identity.Api.Tests
{
    public sealed class InviteEndpointTests
    {
        [Fact]
        public async Task Invites_unmapped_when_writes_disabled()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new IdentityApiFactory(writesEnabled: false);
            using HttpClient client = factory.CreateClient();

            HttpResponseMessage response = await client.PostAsync("/invites", new StringContent(""), cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            EndpointDataSource source = factory.Services.GetRequiredService<EndpointDataSource>();
            bool mapped = false;
            foreach (Endpoint endpoint in source.Endpoints)
            {
                if (endpoint is RouteEndpoint route
                    && route.RoutePattern.RawText is string raw
                    && raw.Contains("invites", StringComparison.Ordinal))
                {
                    mapped = true;
                }
            }

            mapped.ShouldBeFalse();
        }

        [Fact]
        public async Task Invites_without_header_returns_forbidden()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new IdentityApiFactory();
            using HttpClient client = factory.CreateClient();

            HttpResponseMessage response = await client.PostAsync("/invites", JsonContent.Create(new { }), cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);
            body.Contains("identity.owner.required", StringComparison.Ordinal).ShouldBeTrue();
        }

        [Fact]
        public async Task Invites_with_owner_header_returns_student_code()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new IdentityApiFactory();
            using HttpClient client = factory.CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Post, "/invites");
            request.Headers.Add(InviteEndpoints.DevRoleHeader, "owner");
            request.Content = JsonContent.Create(new { role = "owner" });

            HttpResponseMessage response = await client.SendAsync(request, cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Created);
            response.Headers.Location.ShouldBeNull();
            string body = await response.Content.ReadAsStringAsync(cancellationToken);
            body.Contains("passwordHash", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
            using JsonDocument document = JsonDocument.Parse(body);
            document.RootElement.GetProperty("role").GetString().ShouldBe("student");
            string? code = document.RootElement.GetProperty("code").GetString();
            code.ShouldNotBeNullOrWhiteSpace();
        }

        [Fact]
        public async Task Header_outside_development_does_not_issue()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new IdentityApiFactory(writesEnabled: true, environment: "Production");
            using HttpClient client = factory.CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Post, "/invites");
            request.Headers.Add(InviteEndpoints.DevRoleHeader, "owner");

            HttpResponseMessage response = await client.SendAsync(request, cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task Get_accounts_and_invites_are_not_found()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new IdentityApiFactory();
            using HttpClient client = factory.CreateClient();

            HttpResponseMessage accounts = await client.GetAsync("/accounts", cancellationToken);
            HttpResponseMessage invites = await client.GetAsync("/invites", cancellationToken);
            string accountBody = await accounts.Content.ReadAsStringAsync(cancellationToken);
            string inviteBody = await invites.Content.ReadAsStringAsync(cancellationToken);

            accounts.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            invites.StatusCode.ShouldBe(HttpStatusCode.MethodNotAllowed);
            accountBody.Contains("passwordHash", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
            inviteBody.Contains("passwordHash", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
        }

        [Fact]
        public async Task OpenApi_has_no_password_hash()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new IdentityApiFactory();
            using HttpClient client = factory.CreateClient();

            HttpResponseMessage response = await client.GetAsync("/openapi/v1.json", cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);
            body.Contains("passwordHash", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
        }
    }
}