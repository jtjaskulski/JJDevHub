using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using Contact.Application.Ports;
using Contact.Infrastructure.Push;

using Shouldly;

namespace Contact.Push.Tests
{
    public sealed class FcmPayloadTests
    {
        [Fact]
        public async Task Recruiter_request_uses_channel_and_hides_the_key()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using RSA rsa = RSA.Create(2048);
            string pem = rsa.ExportPkcs8PrivateKeyPem();
            string json = AccountJson(pem, "https://oauth2.googleapis.com/token");
            ServiceAccount account = ServiceAccount.Parse(json);
            var log = new RecordingLog();
            var capture = new CaptureHandler();
            using var sender = new FcmSender(capture, account, true, log, TimeProvider.System);
            var notice = new FcmNotice("device-1", "recruiters", "recruiter", "Rekruterzy", "Ada: Cześć", Guid.CreateVersion7());

            await sender.SendAsync(notice, cancellationToken);

            capture.FcmBody.ShouldNotBeNull();
            capture.FcmBody.ShouldContain("\"channel_id\":\"recruiters\"");
            capture.FcmBody.ShouldContain("\"channel\":\"recruiters\"");
            capture.FcmBody.ShouldContain("\"kind\":\"recruiter\"");
            capture.FcmBody.ShouldNotContain("PRIVATE KEY");
            string joined = string.Join('\n', log.Lines);
            joined.ShouldNotContain("PRIVATE KEY");
            joined.ShouldNotContain("ya29.test");
        }

        internal static string AccountJson(string pem, string tokenUri)
        {
            return JsonSerializer.Serialize(new Dictionary<string, string>
            {
                ["project_id"] = "jjdevhub",
                ["client_email"] = "push@jjdevhub.iam.gserviceaccount.com",
                ["private_key"] = pem,
                ["token_uri"] = tokenUri,
            });
        }

        private sealed class CaptureHandler : HttpMessageHandler
        {
            public string? FcmBody { get; private set; }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                string url = request.RequestUri?.AbsoluteUri ?? "";
                if (url.Contains("messages:send", StringComparison.Ordinal))
                {
                    if (request.Content is null)
                    {
                        throw new InvalidOperationException("Brak treści FCM.");
                    }

                    FcmBody = await request.Content.ReadAsStringAsync(cancellationToken);
                    return Json("{\"name\":\"projects/jjdevhub/messages/1\"}");
                }

                return Json("{\"access_token\":\"ya29.test\",\"expires_in\":3600}");
            }

            private static HttpResponseMessage Json(string body)
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(body, Encoding.UTF8, "application/json"),
                };
            }
        }
    }
}