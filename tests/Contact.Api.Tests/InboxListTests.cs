using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

using Contact.Application.ReadModels;
using Contact.Infrastructure.Memory;

using JJDevHub.Auth;
using JJDevHub.Testing;

using Microsoft.Extensions.DependencyInjection;

using Shouldly;

namespace Contact.Api.Tests
{
    public sealed class InboxListTests
    {
        [Fact]
        public async Task Empty_student_inbox_returns_200()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Get("/inquiries/students"), cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await response.Content.ReadAsStringAsync(cancellationToken)).Trim().ShouldBe("[]");
        }

        [Fact]
        public async Task Empty_recruiter_inbox_returns_200()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Get("/inquiries/recruiters"), cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await response.Content.ReadAsStringAsync(cancellationToken)).Trim().ShouldBe("[]");
        }

        [Fact]
        public async Task Take_above_maximum_returns_400()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Get("/inquiries/students?take=101"), cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            (await TypeOf(response, cancellationToken)).ShouldBe("contact.take.invalid");
        }

        [Fact]
        public async Task Take_at_maximum_returns_200()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Get("/inquiries/recruiters?take=100"), cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        [Fact]
        public async Task Missing_take_returns_fifty()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            MemoryInquiryLists lists = factory.Services.GetRequiredService<MemoryInquiryLists>();
            DateTimeOffset oldest = new(2026, 12, 15, 8, 0, 0, TimeSpan.Zero);
            Guid excluded = Guid.CreateVersion7();
            lists.Add(new StudentInquiryItem(excluded, "student-1", "old@example.com", null, "stary", oldest));
            Guid newest = Guid.Empty;
            for (int index = 1; index <= 50; index++)
            {
                newest = Guid.CreateVersion7();
                lists.Add(new StudentInquiryItem(newest, "student-1", "new@example.com", null, "nowy", oldest.AddMinutes(index)));
            }

            using HttpClient client = factory.CreateClient();
            using HttpResponseMessage response = await client.SendAsync(Get("/inquiries/students"), cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);
            using JsonDocument document = JsonDocument.Parse(body);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            document.RootElement.GetArrayLength().ShouldBe(50);
            document.RootElement[0].GetProperty("id").GetGuid().ShouldBe(newest);
            body.Contains(excluded.ToString(), StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
        }

        [Fact]
        public async Task Newest_inquiry_is_first()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            MemoryInquiryLists lists = factory.Services.GetRequiredService<MemoryInquiryLists>();
            var older = Guid.CreateVersion7();
            var newer = Guid.CreateVersion7();
            DateTimeOffset moment = new(2026, 12, 15, 9, 0, 0, TimeSpan.Zero);
            lists.Add(new RecruiterInquiryItem(older, "Ola", "ola@example.com", "wcześniej", moment));
            lists.Add(new RecruiterInquiryItem(newer, "Ada", "ada@example.com", "później", moment.AddMinutes(1)));
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Get("/inquiries/recruiters"), cancellationToken);
            using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            document.RootElement.GetArrayLength().ShouldBe(2);
            document.RootElement[0].GetProperty("id").GetGuid().ShouldBe(newer);
            document.RootElement[0].GetProperty("name").GetString().ShouldBe("Ada");
            document.RootElement[1].GetProperty("id").GetGuid().ShouldBe(older);
        }

        private static HttpRequestMessage Get(string path)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", JwksStub.Shared.Issue(AuthRules.Owner, "owner-1"));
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
