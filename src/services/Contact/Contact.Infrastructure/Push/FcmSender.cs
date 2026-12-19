using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

using Contact.Application.Ports;

namespace Contact.Infrastructure.Push
{
    public sealed class FcmSender : IFcmSender, IDisposable
    {
        private const string Scope = "https://www.googleapis.com/auth/firebase.messaging";

        private readonly HttpClient _http;

        private readonly ServiceAccount? _account;

        private readonly IPushLog _log;

        private readonly TimeProvider _clock;

        private readonly SemaphoreSlim _gate = new(1, 1);

        private string? _accessToken;

        private DateTimeOffset _accessUntil;

        public FcmSender(HttpMessageHandler handler, ServiceAccount? account, bool enabled, IPushLog log, TimeProvider clock)
        {
            if (handler is SocketsHttpHandler sockets)
            {
                sockets.AllowAutoRedirect = false;
            }

            _http = new HttpClient(handler, disposeHandler: true)
            {
                Timeout = TimeSpan.FromSeconds(10),
            };
            _account = account;
            Enabled = enabled;
            _log = log;
            _clock = clock;
        }

        public bool Enabled { get; }

        public void Skip()
        {
            _log.Info("push skipped");
        }

        public async Task SendAsync(FcmNotice notice, CancellationToken cancellationToken)
        {
            ServiceAccount account = RequireAccount();
            string accessToken = await AccessTokenAsync(account, cancellationToken);
            await PostAsync(account, accessToken, notice, cancellationToken);
        }

        public void Dispose()
        {
            _http.Dispose();
            _gate.Dispose();
        }

        private ServiceAccount RequireAccount()
        {
            if (!Enabled || _account is null)
            {
                throw new InvalidOperationException(PushStartup.MissingAccount);
            }

            return _account;
        }

        private async Task<string> AccessTokenAsync(ServiceAccount account, CancellationToken cancellationToken)
        {
            await _gate.WaitAsync(cancellationToken);
            try
            {
                if (_accessToken is not null && _clock.GetUtcNow() < _accessUntil)
                {
                    return _accessToken;
                }

                string assertion = Assertion(account, _clock.GetUtcNow());
                using var request = new HttpRequestMessage(HttpMethod.Post, account.TokenUri);
                request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["grant_type"] = "urn:ietf:params:oauth:grant-type:jwt-bearer",
                    ["assertion"] = assertion,
                });
                using HttpResponseMessage response = await _http.SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    throw new InvalidOperationException("Wysyłka FCM nie doszła.");
                }

                string body = await ReadLimitedAsync(response.Content, cancellationToken);
                (string token, int expiresIn) = ReadToken(body);
                _accessToken = token;
                _accessUntil = _clock.GetUtcNow().AddSeconds(Math.Max(30, expiresIn - 60));
                return token;
            }
            finally
            {
                _gate.Release();
            }
        }

        private async Task PostAsync(ServiceAccount account, string accessToken, FcmNotice notice, CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, SendUrl(account));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            request.Content = new StringContent(Body(notice), Encoding.UTF8, "application/json");
            using HttpResponseMessage response = await _http.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException("Wysyłka FCM nie doszła.");
            }
        }

        private static string Assertion(ServiceAccount account, DateTimeOffset now)
        {
            long issuedAt = now.ToUnixTimeSeconds();
            var payload = new JsonObject
            {
                ["iss"] = account.ClientEmail,
                ["scope"] = Scope,
                ["aud"] = account.TokenUri.AbsoluteUri,
                ["iat"] = issuedAt,
                ["exp"] = issuedAt + 3600,
            };
            string signingInput = Base64Url("{\"alg\":\"RS256\",\"typ\":\"JWT\"}"u8) + "." + Base64Url(Encoding.ASCII.GetBytes(payload.ToJsonString()));
            using RSA rsa = RSA.Create();
            rsa.ImportFromPem(account.PrivateKey);
            byte[] signature = rsa.SignData(Encoding.ASCII.GetBytes(signingInput), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            return signingInput + "." + Base64Url(signature);
        }

        private static (string Token, int ExpiresIn) ReadToken(string body)
        {
            try
            {
                using JsonDocument document = JsonDocument.Parse(body);
                JsonElement root = document.RootElement;
                if (!root.TryGetProperty("access_token", out JsonElement access) || access.ValueKind != JsonValueKind.String)
                {
                    throw new InvalidOperationException("Wysyłka FCM nie doszła.");
                }

                string token = access.GetString() ?? "";
                if (token.Length == 0)
                {
                    throw new InvalidOperationException("Wysyłka FCM nie doszła.");
                }

                int expiresIn = 3600;
                if (root.TryGetProperty("expires_in", out JsonElement expires) && expires.TryGetInt32(out int parsed) && parsed > 0)
                {
                    expiresIn = parsed;
                }

                return (token, expiresIn);
            }
            catch (JsonException)
            {
                throw new InvalidOperationException("Wysyłka FCM nie doszła.");
            }
        }

        private static async Task<string> ReadLimitedAsync(HttpContent content, CancellationToken cancellationToken)
        {
            await using Stream stream = await content.ReadAsStreamAsync(cancellationToken);
            using var reader = new StreamReader(stream, Encoding.UTF8);
            char[] buffer = new char[8192];
            int count = await reader.ReadBlockAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
            return new string(buffer, 0, count);
        }

        private static string Body(FcmNotice notice)
        {
            var root = new JsonObject
            {
                ["message"] = new JsonObject
                {
                    ["token"] = notice.Token,
                    ["notification"] = new JsonObject
                    {
                        ["title"] = notice.Title,
                        ["body"] = notice.Body,
                    },
                    ["data"] = new JsonObject
                    {
                        ["channel"] = notice.Channel,
                        ["kind"] = notice.Kind,
                        ["inquiryId"] = notice.InquiryId.ToString("D"),
                    },
                    ["android"] = new JsonObject
                    {
                        ["notification"] = new JsonObject
                        {
                            ["channel_id"] = notice.Channel,
                        },
                    },
                },
            };
            return root.ToJsonString();
        }

        private static string SendUrl(ServiceAccount account)
        {
            return "https://fcm.googleapis.com/v1/projects/" + account.ProjectId + "/messages:send";
        }

        private static string Base64Url(ReadOnlySpan<byte> bytes)
        {
            return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }
    }
}