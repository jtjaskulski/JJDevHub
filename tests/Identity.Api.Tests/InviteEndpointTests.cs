using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using JJDevHub.Auth;
using JJDevHub.Testing;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

namespace Identity.Api.Tests
{
    public sealed class InviteEndpointTests
    {
        [Fact]
        public async Task Guest_invite_is_unauthorized()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new IdentityApiFactory();
            using HttpClient client = factory.CreateClient();

            HttpResponseMessage response = await client.PostAsync("/invites", JsonContent.Create(new { }), cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            Mapped(factory).ShouldBeTrue();
        }

        [Fact]
        public async Task Student_token_cannot_issue_invite()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new IdentityApiFactory();
            using HttpClient client = factory.CreateClient();
            using HttpRequestMessage request = Invite(AuthRules.Student, "student-1");

            HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            body.Contains("identity.owner.required", StringComparison.Ordinal).ShouldBeTrue();
        }

        [Fact]
        public async Task Owner_token_issues_invite()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new IdentityApiFactory();
            using HttpClient client = factory.CreateClient();
            using HttpRequestMessage request = Invite(AuthRules.Owner, "owner-1");

            HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Created);
            response.Headers.Location.ShouldBeNull();
            body.Contains("passwordHash", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
            using JsonDocument document = JsonDocument.Parse(body);
            document.RootElement.GetProperty("role").GetString().ShouldBe(AuthRules.Student);
            string? code = document.RootElement.GetProperty("code").GetString();
            code.ShouldNotBeNullOrWhiteSpace();
        }

        [Fact]
        public async Task Dev_role_header_does_not_issue()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new IdentityApiFactory();
            using HttpClient client = factory.CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Post, "/invites");
            request.Headers.Add("X-Dev-Role", "owner");
            request.Content = JsonContent.Create(new { });

            HttpResponseMessage response = await client.SendAsync(request, cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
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

        private static HttpRequestMessage Invite(string role, string subject)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/invites");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", JwksStub.Shared.Issue(role, subject));
            request.Content = JsonContent.Create(new { role = "owner" });
            return request;
        }

        private static bool Mapped(IdentityApiFactory factory)
        {
            EndpointDataSource source = factory.Services.GetRequiredService<EndpointDataSource>();
            foreach (Endpoint endpoint in source.Endpoints)
            {
                if (endpoint is RouteEndpoint route
                    && route.RoutePattern.RawText is string raw
                    && raw.Contains("invites", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}