using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

using Contact.Api.Stream;
using Contact.Contracts;

using JJDevHub.Auth;
using JJDevHub.Shared.Kernel;
using JJDevHub.Testing;

using Microsoft.Extensions.DependencyInjection;

using Shouldly;

namespace Contact.Api.Tests
{
    public sealed class InquiryStreamTests
    {
        [Fact]
        public void Notice_omits_message_field()
        {
            var fact = new RecruiterInquiryReceivedV1(
                Guid.CreateVersion7(),
                "Ada",
                "ada@example.com",
                "TAJNA-TRESC",
                DateTimeOffset.UtcNow);
            InquiryNotice? notice = InquiryNotices.Read(EventName.For<RecruiterInquiryReceivedV1>(), ContractJson.Serialize(fact));
            string json = JsonSerializer.Serialize(notice, new JsonSerializerOptions(JsonSerializerDefaults.Web));

            notice.ShouldNotBeNull();
            notice.Kind.ShouldBe("recruiter");
            notice.Id.ShouldBe(fact.InquiryId);
            notice.Sender.ShouldBe("Ada");
            json.ShouldNotContain("TAJNA-TRESC");
            json.ShouldNotContain("message");
        }

        [Fact]
        public void Student_notice_uses_email()
        {
            var fact = new StudentInquiryReceivedV1(
                Guid.CreateVersion7(),
                "student-1",
                "student@example.com",
                "Temat",
                "TAJNA-TRESC",
                DateTimeOffset.UtcNow);
            InquiryNotice? notice = InquiryNotices.Read(EventName.For<StudentInquiryReceivedV1>(), ContractJson.Serialize(fact));

            notice.ShouldNotBeNull();
            notice.Kind.ShouldBe("student");
            notice.Sender.ShouldBe("student@example.com");
        }

        [Fact]
        public async Task Stream_event_has_kind_without_message()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(10);
            var fact = new RecruiterInquiryReceivedV1(
                Guid.CreateVersion7(),
                "Ada",
                "ada@example.com",
                "TAJNA-TRESC",
                DateTimeOffset.UtcNow);
            InquiryNotice? notice = InquiryNotices.Read(EventName.For<RecruiterInquiryReceivedV1>(), ContractJson.Serialize(fact));
            notice.ShouldNotBeNull();
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(limit.Token, cancellationToken);
            using HttpResponseMessage response = await client.SendAsync(OwnerStream(), HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            await using System.IO.Stream body = await response.Content.ReadAsStreamAsync(cancellationToken);
            Task<string> reading = ReadUntilAsync(body, "recruiter", linked.Token);
            InquiryStream stream = factory.Services.GetRequiredService<InquiryStream>();
            int delivered = stream.Publish(notice);
            delivered.ShouldBe(1);
            string text = await reading;
            text.ShouldContain("event: inquiry");
            text.ShouldContain("\"kind\":\"recruiter\"");
            text.ShouldContain("Ada");
            text.ShouldNotContain("TAJNA-TRESC");
        }

        private static HttpRequestMessage OwnerStream()
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/inquiries/stream");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", JwksStub.Shared.Issue(AuthRules.Owner, "owner-1"));
            return request;
        }

        private static async Task<string> ReadUntilAsync(System.IO.Stream stream, string marker, CancellationToken cancellationToken)
        {
            var buffer = new byte[1024];
            var text = new StringBuilder();
            while (!text.ToString().Contains(marker, StringComparison.Ordinal))
            {
                int read = await stream.ReadAsync(buffer, cancellationToken);
                if (read == 0)
                {
                    break;
                }

                text.Append(Encoding.UTF8.GetString(buffer, 0, read));
            }

            return text.ToString();
        }
    }
}
