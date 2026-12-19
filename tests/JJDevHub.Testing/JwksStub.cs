using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Sockets;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using JJDevHub.Auth;

using Microsoft.IdentityModel.Tokens;

namespace JJDevHub.Testing
{
    public sealed class JwksStub : IDisposable
    {
        private readonly HttpListener _listener;

        private readonly RSA _rsa;

        private readonly string _jwks;

        private readonly string _discovery;

        private readonly CancellationTokenSource _stopped = new();

        private JwksStub(HttpListener listener, RSA rsa, string authority, string jwks, string discovery)
        {
            _listener = listener;
            _rsa = rsa;
            _jwks = jwks;
            _discovery = discovery;
            Authority = authority;
            _ = Task.Run(() => ListenAsync(_stopped.Token));
        }

        public static JwksStub Shared { get; } = Start();

        public string Authority { get; }

        public static JwksStub Start()
        {
            int port = FreePort();
            var listener = new HttpListener();
            string authority = "http://127.0.0.1:" + port.ToString();
            listener.Prefixes.Add(authority + "/");
            listener.Start();
            var rsa = RSA.Create(2048);
            return new JwksStub(listener, rsa, authority, Keys(rsa), Discovery(authority));
        }

        public string Issue(string role, string subject)
        {
            return Issue(role, subject, Authority, AuthRules.Audience, DateTimeOffset.UtcNow.AddMinutes(15), null);
        }

        public string Issue(string role, string subject, string email)
        {
            return Issue(role, subject, Authority, AuthRules.Audience, DateTimeOffset.UtcNow.AddMinutes(15), email);
        }

        public string Issue(string role, string subject, string issuer, string audience, DateTimeOffset expires)
        {
            return Issue(role, subject, issuer, audience, expires, null);
        }

        public string Issue(string role, string subject, string issuer, string audience, DateTimeOffset expires, string? email)
        {
            var credentials = new SigningCredentials(new RsaSecurityKey(_rsa) { KeyId = "test" }, SecurityAlgorithms.RsaSha256);
            var handler = new JwtSecurityTokenHandler();
            handler.OutboundClaimTypeMap.Clear();
            var claims = new List<Claim>
            {
                new(AuthRules.Subject, subject),
                new(AuthRules.Role, role),
            };
            if (!string.IsNullOrWhiteSpace(email))
            {
                claims.Add(new Claim("email", email));
            }

            var token = new JwtSecurityToken(
                issuer,
                audience,
                claims,
                expires.UtcDateTime.AddMinutes(-15),
                expires.UtcDateTime,
                credentials);
            return handler.WriteToken(token);
        }

        public void Dispose()
        {
            _stopped.Cancel();
            _listener.Close();
            _rsa.Dispose();
            _stopped.Dispose();
        }

        private async Task ListenAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                HttpListenerContext context;
                try
                {
                    context = await _listener.GetContextAsync().WaitAsync(cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (HttpListenerException)
                {
                    return;
                }
                catch (ObjectDisposedException)
                {
                    return;
                }

                await WriteAsync(context, cancellationToken);
            }
        }

        private async Task WriteAsync(HttpListenerContext context, CancellationToken cancellationToken)
        {
            string path = context.Request.Url?.AbsolutePath ?? "";
            string json = path.EndsWith("jwks.json", StringComparison.Ordinal) ? _jwks : _discovery;
            byte[] body = Encoding.UTF8.GetBytes(json);
            context.Response.StatusCode = 200;
            context.Response.ContentType = "application/json";
            context.Response.ContentLength64 = body.Length;
            await context.Response.OutputStream.WriteAsync(body, cancellationToken);
            context.Response.OutputStream.Close();
        }

        private static int FreePort()
        {
            var tcp = new TcpListener(IPAddress.Loopback, 0);
            tcp.Start();
            int port = ((IPEndPoint)tcp.LocalEndpoint).Port;
            tcp.Stop();
            return port;
        }

        private static string Discovery(string authority)
        {
            return JsonSerializer.Serialize(new Dictionary<string, object>
            {
                ["issuer"] = authority,
                ["jwks_uri"] = authority + "/.well-known/jwks.json",
                ["id_token_signing_alg_values_supported"] = new[] { SecurityAlgorithms.RsaSha256 },
            });
        }

        private static string Keys(RSA rsa)
        {
            RSAParameters parameters = rsa.ExportParameters(false);
            return JsonSerializer.Serialize(new Dictionary<string, object>
            {
                ["keys"] = new object[]
                {
                    new Dictionary<string, string>
                    {
                        ["kty"] = "RSA",
                        ["use"] = "sig",
                        ["kid"] = "test",
                        ["alg"] = SecurityAlgorithms.RsaSha256,
                        ["n"] = Base64UrlEncoder.Encode(parameters.Modulus),
                        ["e"] = Base64UrlEncoder.Encode(parameters.Exponent),
                    },
                },
            });
        }
    }
}