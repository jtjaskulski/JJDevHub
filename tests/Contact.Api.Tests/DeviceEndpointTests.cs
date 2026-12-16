using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using Contact.Application.Ports;

using JJDevHub.Auth;
using JJDevHub.Testing;

using Microsoft.Extensions.DependencyInjection;

using Shouldly;

namespace Contact.Api.Tests
{
    public sealed class DeviceEndpointTests
    {
        [Fact]
        public async Task Owner_can_register_and_delete_device()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage created = await client.SendAsync(
                Send(HttpMethod.Put, new { token = "token-a", platform = "android" }, AuthRules.Owner, "owner-1"),
                cancellationToken);
            created.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            OwnerDevice? stored = await factory.Services.GetRequiredService<IDeviceTokens>().FindAsync("token-a", cancellationToken);
            stored.ShouldNotBeNull();
            stored.OwnerSub.ShouldBe("owner-1");

            using HttpResponseMessage deleted = await client.SendAsync(
                Send(HttpMethod.Delete, new { token = "token-a" }, AuthRules.Owner, "owner-1"),
                cancellationToken);

            deleted.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            (await factory.Services.GetRequiredService<IDeviceTokens>().FindAsync("token-a", cancellationToken)).ShouldBeNull();
        }

        [Fact]
        public async Task Student_cannot_register_device()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage put = await client.SendAsync(
                Send(HttpMethod.Put, new { token = "token-a", platform = "android" }, AuthRules.Student, "student-1"),
                cancellationToken);
            using HttpResponseMessage delete = await client.SendAsync(
                Send(HttpMethod.Delete, new { token = "token-a" }, AuthRules.Student, "student-1"),
                cancellationToken);

            put.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            delete.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task Guest_cannot_register_device()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage put = await client.SendAsync(
                Send(HttpMethod.Put, new { token = "token-a", platform = "android" }, null, null),
                cancellationToken);
            using HttpResponseMessage delete = await client.SendAsync(
                Send(HttpMethod.Delete, new { token = "token-a" }, null, null),
                cancellationToken);

            put.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            delete.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Delete_removes_only_the_named_token()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();
            await client.SendAsync(Send(HttpMethod.Put, new { token = "token-a", platform = "android" }, AuthRules.Owner, "owner-1"), cancellationToken);
            await client.SendAsync(Send(HttpMethod.Put, new { token = "token-b", platform = "ios" }, AuthRules.Owner, "owner-1"), cancellationToken);

            using HttpResponseMessage deleted = await client.SendAsync(
                Send(HttpMethod.Delete, new { token = "token-a" }, AuthRules.Owner, "owner-1"),
                cancellationToken);

            deleted.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            IDeviceTokens tokens = factory.Services.GetRequiredService<IDeviceTokens>();
            (await tokens.FindAsync("token-a", cancellationToken)).ShouldBeNull();
            OwnerDevice? kept = await tokens.FindAsync("token-b", cancellationToken);
            kept.ShouldNotBeNull();
            kept.Token.ShouldBe("token-b");
        }

        [Fact]
        public async Task Delete_leaves_another_owners_token()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();
            await client.SendAsync(Send(HttpMethod.Put, new { token = "token-a", platform = "android" }, AuthRules.Owner, "owner-1"), cancellationToken);

            using HttpResponseMessage deleted = await client.SendAsync(
                Send(HttpMethod.Delete, new { token = "token-a" }, AuthRules.Owner, "owner-2"),
                cancellationToken);

            deleted.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            OwnerDevice? stored = await factory.Services.GetRequiredService<IDeviceTokens>().FindAsync("token-a", cancellationToken);
            stored.ShouldNotBeNull();
            stored.OwnerSub.ShouldBe("owner-1");
        }

        [Fact]
        public async Task Second_put_replaces_owner()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();
            await client.SendAsync(Send(HttpMethod.Put, new { token = "token-a", platform = "android" }, AuthRules.Owner, "owner-1"), cancellationToken);

            using HttpResponseMessage replaced = await client.SendAsync(
                Send(HttpMethod.Put, new { token = "token-a", platform = "ios" }, AuthRules.Owner, "owner-2"),
                cancellationToken);

            replaced.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            OwnerDevice? stored = await factory.Services.GetRequiredService<IDeviceTokens>().FindAsync("token-a", cancellationToken);
            stored.ShouldNotBeNull();
            stored.OwnerSub.ShouldBe("owner-2");
            stored.Platform.ShouldBe("ios");
        }

        [Fact]
        public async Task Blank_token_is_rejected()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                Send(HttpMethod.Put, new { token = "  ", platform = "android" }, AuthRules.Owner, "owner-1"),
                cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
            (await TypeOf(response, cancellationToken)).ShouldBe("contact.device.token.blank");
        }

        [Fact]
        public async Task Recruiter_post_succeeds_without_push()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();
            var request = new HttpRequestMessage(HttpMethod.Post, "/inquiries/recruiter")
            {
                Content = JsonContent.Create(new { name = "Ada", email = "ada@example.com", message = "Dzień dobry" }),
            };
            request.Headers.TryAddWithoutValidation("Idempotency-Key", "key-1");

            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Created);
        }

        private static HttpRequestMessage Send(HttpMethod method, object body, string? role, string? subject)
        {
            var request = new HttpRequestMessage(method, "/devices")
            {
                Content = JsonContent.Create(body),
            };
            if (role is not null && subject is not null)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", JwksStub.Shared.Issue(role, subject));
            }

            return request;
        }

        private static async Task<string> TypeOf(HttpResponseMessage response, CancellationToken cancellationToken)
        {
            string body = await response.Content.ReadAsStringAsync(cancellationToken);
            using JsonDocument document = JsonDocument.Parse(body);
            return document.RootElement.GetProperty("type").GetString() ?? "";
        }
    }
}