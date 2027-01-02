using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Identity.Application.UseCases;
using Identity.Application.UseCases.Handlers;
using Identity.Domain;

using JJDevHub.Shared.Kernel;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;

using Shouldly;

namespace Identity.Api.Tests
{
    public sealed class LoginEndpointTests
    {
        private const string Password = "not-a-real-password";

        [Fact]
        public async Task Html_login_failure_redirects_to_the_web_form()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new IdentityApiFactory();
            factory.SeedAccount(AccountOf("student@example.com", Password));
            using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
            });
            using var request = new HttpRequestMessage(HttpMethod.Post, "/account/login");
            request.Headers.Accept.ParseAdd("text/html");
            request.Content = Form("student@example.com", "other-password");

            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
            string location = response.Headers.Location?.ToString() ?? "";

            response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
            location.Contains("/login?", StringComparison.Ordinal).ShouldBeTrue();
            location.Contains("failed=1", StringComparison.Ordinal).ShouldBeTrue();
            location.Contains("other-password", StringComparison.Ordinal).ShouldBeFalse();
        }

        [Fact]
        public async Task Successful_login_sets_cookie_path_root()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new IdentityApiFactory();
            factory.SeedAccount(AccountOf("student@example.com", Password));
            using HttpClient client = factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false,
            });
            using var request = new HttpRequestMessage(HttpMethod.Post, "/account/login");
            request.Content = Form("student@example.com", Password);

            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
            string cookie = LoginCookie(response);

            response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
            cookie.Contains("path=/", StringComparison.OrdinalIgnoreCase).ShouldBeTrue();
        }

        [Fact]
        public async Task Unknown_email_and_wrong_password_share_credentials_invalid()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            const string knownEmail = "student@example.com";
            const string missingEmail = "missing@example.com";
            await using var factory = new IdentityApiFactory();
            factory.SeedAccount(AccountOf(knownEmail, Password));
            using HttpClient client = factory.CreateClient();
            using var unknownForm = Form(missingEmail, Password);
            using var wrongForm = Form(knownEmail, "other-password");

            using HttpResponseMessage unknown = await client.PostAsync("/account/login", unknownForm, cancellationToken);
            using HttpResponseMessage wrong = await client.PostAsync("/account/login", wrongForm, cancellationToken);
            string unknownBody = await unknown.Content.ReadAsStringAsync(cancellationToken);
            string wrongBody = await wrong.Content.ReadAsStringAsync(cancellationToken);
            string unknownType = TypeOf(unknownBody);
            string wrongType = TypeOf(wrongBody);

            unknown.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            wrong.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            unknownType.ShouldBe(AuthenticateAccountHandler.InvalidCredentials);
            wrongType.ShouldBe(unknownType);
            unknownBody.Contains(knownEmail, StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
            unknownBody.Contains(missingEmail, StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
            wrongBody.Contains(knownEmail, StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
            wrongBody.Contains(missingEmail, StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
        }

        [Fact]
        public async Task Unknown_invite_keeps_domain_code()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new IdentityApiFactory();
            using HttpClient client = factory.CreateClient();
            string code = InviteCodes.Create();

            using HttpResponseMessage response = await client.PostAsJsonAsync(
                "/register",
                new { email = "student@example.com", password = "student-secret-phrase", code },
                cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
            body.Contains("identity.invite.unknown", StringComparison.Ordinal).ShouldBeTrue();
            body.Contains(AuthenticateAccountHandler.InvalidCredentials, StringComparison.Ordinal).ShouldBeFalse();
        }

        private static FormUrlEncodedContent Form(string email, string password)
        {
            return new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["email"] = email,
                ["password"] = password,
                ["returnUrl"] = "/connect/authorize",
            });
        }

        private static string LoginCookie(HttpResponseMessage response)
        {
            string? cookie = null;
            foreach (string value in response.Headers.GetValues("Set-Cookie"))
            {
                if (value.StartsWith("jjdevhub.identity.login", StringComparison.Ordinal))
                {
                    cookie = value;
                    break;
                }
            }

            cookie.ShouldNotBeNull();
            return cookie;
        }

        private static string TypeOf(string body)
        {
            using JsonDocument document = JsonDocument.Parse(body);
            return document.RootElement.GetProperty("type").GetString() ?? "";
        }

        private static Account AccountOf(string email, string password)
        {
            var hasher = new PasswordHasher<Account>();
            Result<Account> shell = Account.Create(email, "pending", Account.Student, TimeProvider.System);
            shell.IsSuccess.ShouldBeTrue();
            string hash = hasher.HashPassword(shell.Value, password);
            Result<Account> created = Account.Create(email, hash, Account.Student, TimeProvider.System);
            created.IsSuccess.ShouldBeTrue();
            return created.Value;
        }
    }
}