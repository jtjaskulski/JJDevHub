using System.Collections.Immutable;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using Identity.Application.Ports;
using Identity.Domain;

using JJDevHub.Shared.Kernel;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;

using OpenIddict.Abstractions;

using Shouldly;

using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Identity.Api.Tests
{
    [Collection(IdentityOidcCollection.Name)]
    public sealed class PkceTests(IdentityOidcFixture fixture)
    {
        private const string Password = "not-a-real-password";

        private const string Redirect = "http://localhost:5173/callback";

        private const string Web = "jjdevhub-web";

        private static readonly string[] PrivateFields = ["d", "p", "q", "dp", "dq", "qi"];

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Authorization_code_with_pkce_issues_role_from_account()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using HttpClient client = Client();
            Issued issued = await IssueAsync(client, Account.Student, null, cancellationToken);

            using JsonDocument token = JsonDocument.Parse(issued.Body);
            using JsonDocument payload = Payload(issued.AccessToken);
            payload.RootElement.GetProperty("role").GetString().ShouldBe(Account.Student);
            payload.RootElement.GetProperty("sub").GetString().ShouldBe(issued.AccountId.ToString());
            payload.RootElement.GetProperty("aud").GetString().ShouldBe("jjdevhub");
            using JsonDocument header = Header(issued.AccessToken);
            header.RootElement.GetProperty("alg").GetString().ShouldBe("RS256");
            issued.Body.Contains(Password, StringComparison.Ordinal).ShouldBeFalse();
            issued.Body.Contains(issued.PasswordHash, StringComparison.Ordinal).ShouldBeFalse();
            payload.RootElement.GetRawText().Contains(Password, StringComparison.Ordinal).ShouldBeFalse();
            token.RootElement.GetProperty("access_token").GetString().ShouldNotBeNullOrWhiteSpace();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Token_response_has_no_private_key_material()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using HttpClient client = Client();
            Issued issued = await IssueAsync(client, Account.Student, null, cancellationToken);
            using JsonDocument token = JsonDocument.Parse(issued.Body);
            using JsonDocument payload = Payload(issued.AccessToken);
            using JsonDocument header = Header(issued.AccessToken);
            RejectPrivate(token.RootElement);
            RejectPrivate(payload.RootElement);
            RejectPrivate(header.RootElement);

            using HttpResponseMessage discovery = await client.GetAsync(
                "/.well-known/openid-configuration",
                cancellationToken);
            discovery.StatusCode.ShouldBe(HttpStatusCode.OK);
            using JsonDocument configuration = JsonDocument.Parse(await discovery.Content.ReadAsStringAsync(cancellationToken));
            string? jwksUri = configuration.RootElement.GetProperty("jwks_uri").GetString();
            jwksUri.ShouldNotBeNull();
            jwksUri.EndsWith("jwks.json", StringComparison.Ordinal).ShouldBeTrue();
            using HttpResponseMessage jwks = await client.GetAsync(new Uri(jwksUri).PathAndQuery, cancellationToken);
            jwks.StatusCode.ShouldBe(HttpStatusCode.OK);
            using JsonDocument keys = JsonDocument.Parse(await jwks.Content.ReadAsStringAsync(cancellationToken));
            RejectPrivate(keys.RootElement);
            bool publicKey = false;
            foreach (JsonElement key in keys.RootElement.GetProperty("keys").EnumerateArray())
            {
                if (key.TryGetProperty("n", out _) && key.TryGetProperty("e", out _))
                {
                    publicKey = true;
                }
            }

            publicKey.ShouldBeTrue();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Password_grant_is_rejected()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using HttpClient client = Client();
            TokenResult denied = await PostTokenAsync(
                client,
                new Dictionary<string, string>
                {
                    ["grant_type"] = "password",
                    ["username"] = "student@example.com",
                    ["password"] = Password,
                    ["client_id"] = Web,
                },
                cancellationToken);

            denied.Status.ShouldBe(HttpStatusCode.BadRequest);
            using JsonDocument document = JsonDocument.Parse(denied.Body);
            document.RootElement.GetProperty("error").GetString().ShouldNotBeNullOrWhiteSpace();
            document.RootElement.TryGetProperty("access_token", out _).ShouldBeFalse();
            denied.Body.Contains(Password, StringComparison.Ordinal).ShouldBeFalse();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Implicit_response_type_is_rejected()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using HttpClient client = Client();
            (string _, string challenge) = PkcePair();
            using HttpResponseMessage response = await client.GetAsync(
                AuthorizeUrl(Redirect, challenge, "S256", "token", null),
                cancellationToken);

            Rejected(response, await response.Content.ReadAsStringAsync(cancellationToken)).ShouldBeTrue();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Plain_pkce_method_is_rejected()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using HttpClient client = Client();
            (string _, string challenge) = PkcePair();
            using HttpResponseMessage response = await client.GetAsync(
                AuthorizeUrl(Redirect, challenge, "plain", "code", null),
                cancellationToken);

            Rejected(response, await response.Content.ReadAsStringAsync(cancellationToken)).ShouldBeTrue();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Unknown_redirect_uri_is_rejected()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using HttpClient client = Client();
            (string _, string challenge) = PkcePair();
            using HttpResponseMessage response = await client.GetAsync(
                AuthorizeUrl("https://evil.example/callback", challenge, "S256", "code", null),
                cancellationToken);

            Rejected(response, await response.Content.ReadAsStringAsync(cancellationToken)).ShouldBeTrue();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Wrong_code_verifier_is_rejected()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using HttpClient client = Client();
            (string verifier, string code, _) = await CodeAsync(client, Account.Student, null, cancellationToken);
            TokenResult denied = await ExchangeAsync(client, code, verifier + "x", cancellationToken);

            denied.Status.ShouldBe(HttpStatusCode.BadRequest);
            using JsonDocument document = JsonDocument.Parse(denied.Body);
            document.RootElement.GetProperty("error").GetString().ShouldNotBeNullOrWhiteSpace();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Authorization_code_reuse_is_rejected()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using HttpClient client = Client();
            (string verifier, string code, _) = await CodeAsync(client, Account.Student, null, cancellationToken);
            TokenResult first = await ExchangeAsync(client, code, verifier, cancellationToken);
            TokenResult second = await ExchangeAsync(client, code, verifier, cancellationToken);

            first.Status.ShouldBe(HttpStatusCode.OK);
            second.Status.ShouldBe(HttpStatusCode.BadRequest);
            using JsonDocument document = JsonDocument.Parse(second.Body);
            document.RootElement.TryGetProperty("access_token", out _).ShouldBeFalse();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Refresh_reuse_is_rejected()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using HttpClient client = Client();
            Issued issued = await IssueAsync(client, Account.Student, null, cancellationToken);
            var form = new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["refresh_token"] = issued.RefreshToken,
                ["client_id"] = Web,
            };
            TokenResult first = await PostTokenAsync(client, form, cancellationToken);
            TokenResult second = await PostTokenAsync(client, form, cancellationToken);

            first.Status.ShouldBe(HttpStatusCode.OK);
            second.Status.ShouldBe(HttpStatusCode.BadRequest);
            using JsonDocument document = JsonDocument.Parse(second.Body);
            document.RootElement.GetProperty("error").GetString().ShouldNotBeNullOrWhiteSpace();
            document.RootElement.TryGetProperty("access_token", out _).ShouldBeFalse();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Access_token_expires_in_fifteen_minutes()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using HttpClient client = Client();
            Issued issued = await IssueAsync(client, Account.Student, null, cancellationToken);
            using JsonDocument token = JsonDocument.Parse(issued.Body);
            using JsonDocument payload = Payload(issued.AccessToken);
            int expiresIn = token.RootElement.GetProperty("expires_in").GetInt32();
            expiresIn.ShouldBeInRange(899, 900);
            long exp = payload.RootElement.GetProperty("exp").GetInt64();
            long iat = payload.RootElement.GetProperty("iat").GetInt64();
            (exp - iat).ShouldBeInRange(899, 900);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Refresh_token_expires_in_fourteen_days()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using HttpClient client = Client();
            DateTimeOffset started = DateTimeOffset.UtcNow;
            Issued issued = await IssueAsync(client, Account.Student, null, cancellationToken);
            await using AsyncServiceScope scope = fixture.Factory.Services.CreateAsyncScope();
            IOpenIddictTokenManager tokens = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
            DateTimeOffset? longest = null;
            await foreach (object token in tokens.FindBySubjectAsync(issued.AccountId.ToString(), cancellationToken))
            {
                DateTimeOffset? expiration = await tokens.GetExpirationDateAsync(token, cancellationToken);
                if (expiration is null)
                {
                    continue;
                }

                if (longest is null || expiration.Value > longest.Value)
                {
                    longest = expiration;
                }
            }

            longest.ShouldNotBeNull();
            TimeSpan life = longest.Value - started;
            life.TotalDays.ShouldBeGreaterThan(13.9);
            life.TotalDays.ShouldBeLessThan(14.1);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Client_role_parameter_does_not_override_account()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using HttpClient client = Client();
            Issued issued = await IssueAsync(client, Account.Student, "&role=owner", cancellationToken);

            using JsonDocument payload = Payload(issued.AccessToken);
            payload.RootElement.GetProperty("role").GetString().ShouldBe(Account.Student);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Seeded_clients_are_public_without_secret()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var second = new IdentityOidcFactory(fixture.ConnectionString);
            using HttpClient client = second.CreateClient();
            using HttpResponseMessage discovery = await client.GetAsync("/.well-known/openid-configuration", cancellationToken);
            discovery.StatusCode.ShouldBe(HttpStatusCode.OK);

            await using AsyncServiceScope scope = fixture.Factory.Services.CreateAsyncScope();
            IOpenIddictApplicationManager manager = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();
            (await manager.CountAsync(cancellationToken)).ShouldBe(2);
            await AssertPublicAsync(manager, Web, [Redirect, "https://jjdevhub.com/callback"], cancellationToken);
            await AssertPublicAsync(manager, "jjdevhub-mobile", ["jjdevhub://callback"], cancellationToken);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Login_failure_uses_one_credentials_code()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Account account = await AddAccountAsync(Account.Student, cancellationToken);
            using HttpClient client = Client();
            TokenResult unknown = await LoginAsync(client, "missing@example.com", Password, "/connect/authorize", cancellationToken);
            TokenResult wrong = await LoginAsync(client, account.Email, "other-password", "/connect/authorize", cancellationToken);

            unknown.Status.ShouldBe(HttpStatusCode.Unauthorized);
            wrong.Status.ShouldBe(unknown.Status);
            unknown.Body.Contains("identity.credentials.invalid", StringComparison.Ordinal).ShouldBeTrue();
            wrong.Body.Contains("identity.credentials.invalid", StringComparison.Ordinal).ShouldBeTrue();
            unknown.Body.Contains(Password, StringComparison.Ordinal).ShouldBeFalse();
            wrong.Body.Contains("other-password", StringComparison.Ordinal).ShouldBeFalse();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task External_return_url_is_rejected()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Account account = await AddAccountAsync(Account.Student, cancellationToken);
            using HttpClient client = Client();
            TokenResult response = await LoginAsync(client, account.Email, Password, "https://evil.example", cancellationToken);

            response.Status.ShouldBe(HttpStatusCode.BadRequest);
            response.Body.Contains("identity.return.external", StringComparison.Ordinal).ShouldBeTrue();
            response.Body.Contains(Password, StringComparison.Ordinal).ShouldBeFalse();
        }

        private HttpClient Client()
        {
            return fixture.Factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
                HandleCookies = true,
            });
        }

        private async Task<Issued> IssueAsync(
            HttpClient client,
            string role,
            string? extra,
            CancellationToken cancellationToken)
        {
            (string verifier, string code, Account account) = await CodeAsync(client, role, extra, cancellationToken);
            TokenResult token = await ExchangeAsync(client, code, verifier, cancellationToken);
            token.Status.ShouldBe(HttpStatusCode.OK);
            using JsonDocument document = JsonDocument.Parse(token.Body);
            string? access = document.RootElement.GetProperty("access_token").GetString();
            string? refresh = document.RootElement.GetProperty("refresh_token").GetString();
            access.ShouldNotBeNullOrWhiteSpace();
            refresh.ShouldNotBeNullOrWhiteSpace();
            return new Issued(access, refresh, token.Body, account.Id, account.PasswordHash);
        }

        private async Task<(string Verifier, string Code, Account Account)> CodeAsync(
            HttpClient client,
            string role,
            string? extra,
            CancellationToken cancellationToken)
        {
            Account account = await AddAccountAsync(role, cancellationToken);
            (string verifier, string challenge) = PkcePair();
            using HttpResponseMessage first = await client.GetAsync(
                AuthorizeUrl(Redirect, challenge, "S256", "code", extra),
                cancellationToken);
            first.StatusCode.ShouldBe(HttpStatusCode.Redirect);
            string login = Location(first);
            login.Contains("/login?", StringComparison.Ordinal).ShouldBeTrue();
            TokenResult logged = await LoginAsync(
                client,
                account.Email,
                Password,
                QueryValue(login, "returnUrl"),
                cancellationToken);
            logged.Status.ShouldBe(HttpStatusCode.Redirect);
            using HttpResponseMessage authorized = await client.GetAsync(logged.Location, cancellationToken);
            authorized.StatusCode.ShouldBe(HttpStatusCode.Redirect);
            string callback = Location(authorized);
            string code = QueryValue(callback, "code");
            code.ShouldNotBeNullOrWhiteSpace();
            return (verifier, code, account);
        }

        private async Task<Account> AddAccountAsync(string role, CancellationToken cancellationToken)
        {
            await using AsyncServiceScope scope = fixture.Factory.Services.CreateAsyncScope();
            PasswordHasher<Account> hasher = scope.ServiceProvider.GetRequiredService<PasswordHasher<Account>>();
            string email = role + "-" + Guid.NewGuid().ToString("N") + "@example.com";
            Result<Account> shell = Account.Create(email, "pending", role, TimeProvider.System);
            shell.IsSuccess.ShouldBeTrue();
            string hash = hasher.HashPassword(shell.Value, Password);
            Result<Account> created = Account.Create(email, hash, role, TimeProvider.System);
            created.IsSuccess.ShouldBeTrue();
            await scope.ServiceProvider.GetRequiredService<IAccountRepository>()
                .AddAsync(created.Value, cancellationToken);
            await scope.ServiceProvider.GetRequiredService<IUnitOfWork>()
                .SaveChangesAsync(cancellationToken);
            return created.Value;
        }

        private static async Task<TokenResult> ExchangeAsync(
            HttpClient client,
            string code,
            string verifier,
            CancellationToken cancellationToken)
        {
            return await PostTokenAsync(
                client,
                new Dictionary<string, string>
                {
                    ["grant_type"] = "authorization_code",
                    ["code"] = code,
                    ["redirect_uri"] = Redirect,
                    ["client_id"] = Web,
                    ["code_verifier"] = verifier,
                },
                cancellationToken);
        }

        private static async Task<TokenResult> PostTokenAsync(
            HttpClient client,
            Dictionary<string, string> form,
            CancellationToken cancellationToken)
        {
            using var content = new FormUrlEncodedContent(form);
            using HttpResponseMessage response = await client.PostAsync("/connect/token", content, cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);
            return new TokenResult(response.StatusCode, body, "");
        }

        private static async Task<TokenResult> LoginAsync(
            HttpClient client,
            string email,
            string password,
            string returnUrl,
            CancellationToken cancellationToken)
        {
            using var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["email"] = email,
                ["password"] = password,
                ["returnUrl"] = returnUrl,
            });
            using HttpResponseMessage response = await client.PostAsync("/account/login", content, cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);
            string location = response.Headers.Location?.ToString() ?? "";
            return new TokenResult(response.StatusCode, body, location);
        }

        private static string AuthorizeUrl(string redirect, string challenge, string method, string responseType, string? extra)
        {
            string url = "/connect/authorize?client_id=" + Web
                + "&redirect_uri=" + Uri.EscapeDataString(redirect)
                + "&response_type=" + responseType
                + "&scope=" + Uri.EscapeDataString("openid profile email roles offline_access")
                + "&code_challenge=" + Uri.EscapeDataString(challenge)
                + "&code_challenge_method=" + method
                + "&state=state";
            if (extra is not null)
            {
                url += extra;
            }

            return url;
        }

        private static (string Verifier, string Challenge) PkcePair()
        {
            string verifier = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
            string challenge = WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
            return (verifier, challenge);
        }

        private static string Location(HttpResponseMessage response)
        {
            string? location = response.Headers.Location?.ToString();
            location.ShouldNotBeNullOrWhiteSpace();
            return location;
        }

        private static string QueryValue(string location, string name)
        {
            string query = location;
            int question = query.IndexOf('?', StringComparison.Ordinal);
            if (question >= 0)
            {
                query = query[(question + 1)..];
            }

            foreach (string pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] parts = pair.Split('=', 2);
                if (parts.Length == 2 && Uri.UnescapeDataString(parts[0]) == name)
                {
                    return Uri.UnescapeDataString(parts[1]);
                }
            }

            return "";
        }

        private static bool Rejected(HttpResponseMessage response, string body)
        {
            string location = response.Headers.Location?.ToString() ?? "";
            bool error = (int)response.StatusCode >= 400 || location.Contains("error=", StringComparison.Ordinal);
            return error
                && !location.Contains("access_token=", StringComparison.Ordinal)
                && !body.Contains("access_token", StringComparison.Ordinal);
        }

        private static void RejectPrivate(JsonElement element)
        {
            if (element.ValueKind == JsonValueKind.Object)
            {
                foreach (JsonProperty property in element.EnumerateObject())
                {
                    PrivateFields.Contains(property.Name).ShouldBeFalse();
                    RejectPrivate(property.Value);
                }

                return;
            }

            if (element.ValueKind != JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement item in element.EnumerateArray())
            {
                RejectPrivate(item);
            }
        }

        private static JsonDocument Header(string jwt)
        {
            return JsonDocument.Parse(Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(Part(jwt, 0))));
        }

        private static JsonDocument Payload(string jwt)
        {
            return JsonDocument.Parse(Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(Part(jwt, 1))));
        }

        private static string Part(string jwt, int index)
        {
            string[] parts = jwt.Split('.');
            parts.Length.ShouldBe(3);
            return parts[index];
        }

        private static async Task AssertPublicAsync(
            IOpenIddictApplicationManager manager,
            string clientId,
            string[] redirects,
            CancellationToken cancellationToken)
        {
            object? application = await manager.FindByClientIdAsync(clientId, cancellationToken);
            application.ShouldNotBeNull();
            string? type = await manager.GetClientTypeAsync(application, cancellationToken);
            type.ShouldBe(ClientTypes.Public);
            ImmutableArray<string> registered = await manager.GetRedirectUrisAsync(application, cancellationToken);
            registered.Length.ShouldBe(redirects.Length);
            foreach (string redirect in redirects)
            {
                registered.Contains(redirect).ShouldBeTrue();
            }
            ImmutableArray<string> requirements = await manager.GetRequirementsAsync(application, cancellationToken);
            requirements.Contains(Requirements.Features.ProofKeyForCodeExchange).ShouldBeTrue();
            PropertyInfo? secret = application.GetType().GetProperty("ClientSecret");
            secret.ShouldNotBeNull();
            object? value = secret.GetValue(application);
            (value is null || value is string text && text.Length == 0).ShouldBeTrue();
        }

        private sealed record Issued(string AccessToken, string RefreshToken, string Body, Guid AccountId, string PasswordHash);

        private readonly record struct TokenResult(HttpStatusCode Status, string Body, string Location);
    }
}