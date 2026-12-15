using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using Contact.Infrastructure.Memory;

using JJDevHub.Auth;
using JJDevHub.Testing;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

namespace Contact.Api.Tests
{
    public sealed class ContactEndpointTests
    {
        [Fact]
        public async Task Student_post_returns_201()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                Post("/inquiries/student", new { message = "Treść", topic = "Temat", email = "other@example.com" }, AuthRules.Student, "student-1", "student@example.com", "key-1"),
                cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Created);
            response.Headers.Location.ShouldBeNull();
            MemoryInquiryStore store = factory.Services.GetRequiredService<MemoryInquiryStore>();
            store.Students.Count.ShouldBe(1);
            store.Students[0].Email.ShouldBe("student@example.com");
            store.Students[0].Topic.ShouldBe("Temat");
        }

        [Fact]
        public async Task Owner_post_returns_403_with_inquiry_student_forbidden()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                Post("/inquiries/student", new { message = "Treść" }, AuthRules.Owner, "owner-1", "owner@example.com", "key-1"),
                cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            (await TypeOf(response, cancellationToken)).ShouldBe("inquiry.student.forbidden");
        }

        [Fact]
        public async Task Guest_post_returns_401()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                Post("/inquiries/student", new { message = "Treść" }, null, null, null, "key-1"),
                cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Blank_message_returns_422()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                Post("/inquiries/student", new { message = "  " }, AuthRules.Student, "student-1", "student@example.com", "key-1"),
                cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
            (await TypeOf(response, cancellationToken)).ShouldBe("contact.message.blank");
        }

        [Fact]
        public async Task Recruiter_post_without_token_returns_201()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                Post("/inquiries/recruiter", new { name = "Ada", email = "Ada@Example.com", message = "Dzień dobry" }, null, null, null, "key-1"),
                cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Created);
            MemoryInquiryStore store = factory.Services.GetRequiredService<MemoryInquiryStore>();
            store.Recruiters.Count.ShouldBe(1);
            store.Recruiters[0].Email.ShouldBe("ada@example.com");
        }

        [Fact]
        public async Task Second_post_with_same_key_replays()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();
            object body = new { name = "Ada", email = "ada@example.com", message = "Dzień dobry" };

            using HttpResponseMessage first = await client.SendAsync(Post("/inquiries/recruiter", body, null, null, null, "same"), cancellationToken);
            using HttpResponseMessage second = await client.SendAsync(Post("/inquiries/recruiter", body, null, null, null, "same"), cancellationToken);

            first.StatusCode.ShouldBe(HttpStatusCode.Created);
            second.StatusCode.ShouldBe(HttpStatusCode.Created);
            second.Headers.Contains("Idempotent-Replayed").ShouldBeTrue();
            (await IdOf(first, cancellationToken)).ShouldBe(await IdOf(second, cancellationToken));
            factory.Services.GetRequiredService<MemoryInquiryStore>().Recruiters.Count.ShouldBe(1);
        }

        [Fact]
        public async Task Same_key_different_body_returns_409()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage first = await client.SendAsync(
                Post("/inquiries/recruiter", new { name = "Ada", email = "ada@example.com", message = "Raz" }, null, null, null, "same"),
                cancellationToken);
            using HttpResponseMessage second = await client.SendAsync(
                Post("/inquiries/recruiter", new { name = "Ada", email = "ada@example.com", message = "Dwa" }, null, null, null, "same"),
                cancellationToken);

            first.StatusCode.ShouldBe(HttpStatusCode.Created);
            second.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            (await TypeOf(second, cancellationToken)).ShouldBe("contact.idempotency.mismatch");
        }

        [Fact]
        public async Task Missing_idempotency_key_returns_400()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                Post("/inquiries/recruiter", new { name = "Ada", email = "ada@example.com", message = "Treść" }, null, null, null, null),
                cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            (await TypeOf(response, cancellationToken)).ShouldBe("contact.idempotency.required");
        }

        [Fact]
        public async Task Invalid_bearer_returns_401()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();
            var request = Post("/inquiries/student", new { message = "Treść" }, null, null, null, "key-1");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-token");

            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            (await TypeOf(response, cancellationToken)).ShouldBe("contact.token.invalid");
        }

        private static HttpRequestMessage Post(string path, object body, string? role, string? subject, string? email, string? key)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, path)
            {
                Content = JsonContent.Create(body),
            };
            if (role is not null && subject is not null)
            {
                string token = email is null
                    ? JwksStub.Shared.Issue(role, subject)
                    : JwksStub.Shared.Issue(role, subject, email);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            if (key is not null)
            {
                request.Headers.TryAddWithoutValidation("Idempotency-Key", key);
            }

            return request;
        }

        private static async Task<string> TypeOf(HttpResponseMessage response, CancellationToken cancellationToken)
        {
            string body = await response.Content.ReadAsStringAsync(cancellationToken);
            using JsonDocument document = JsonDocument.Parse(body);
            return document.RootElement.GetProperty("type").GetString() ?? "";
        }

        private static async Task<Guid> IdOf(HttpResponseMessage response, CancellationToken cancellationToken)
        {
            string body = await response.Content.ReadAsStringAsync(cancellationToken);
            using JsonDocument document = JsonDocument.Parse(body);
            return document.RootElement.GetProperty("id").GetGuid();
        }

        private sealed class ContactApiFactory : WebApplicationFactory<Program>
        {
            protected override void ConfigureWebHost(IWebHostBuilder builder)
            {
                builder.UseSetting("Contact:Memory", "true");
                builder.UseSetting("Auth:Authority", JwksStub.Shared.Authority);
            }
        }
    }
}