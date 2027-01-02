using System.Security.Claims;

using Identity.Application.UseCases.Commands;
using Identity.Application.UseCases.Handlers;
using Identity.Domain;

using JJDevHub.Shared.Kernel;

using Microsoft.AspNetCore.Authentication;

using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Identity.Api.Endpoints
{
    public static class LoginEndpoints
    {
        public const string Scheme = "Identity.Login";

        public const string ExternalReturn = "identity.return.external";

        public static void Add(IServiceCollection services)
        {
            services.AddAuthentication(Scheme)
                .AddCookie(Scheme, options =>
                {
                    options.Cookie.Name = "jjdevhub.identity.login";
                    options.Cookie.HttpOnly = true;
                    options.Cookie.Path = "/";
                    options.Cookie.SameSite = SameSiteMode.Lax;
                    options.ExpireTimeSpan = TimeSpan.FromMinutes(10);
                    options.SlidingExpiration = false;
                });
            services.AddAuthorization();
        }

        public static void Map(WebApplication app)
        {
            app.MapPost("/account/login", LoginAsync);
        }

        private static async Task<IResult> LoginAsync(
            HttpContext httpContext,
            AuthenticateAccountHandler handler,
            CancellationToken cancellationToken)
        {
            IFormCollection form = await httpContext.Request.ReadFormAsync(cancellationToken);
            string email = form["email"].ToString();
            string password = form["password"].ToString();
            string returnUrl = form["returnUrl"].ToString();
            if (!IsLocal(returnUrl))
            {
                return ProblemResults.Status(httpContext, StatusCodes.Status400BadRequest, ExternalReturn);
            }

            Result<Account> authenticated = await handler.HandleAsync(
                new AuthenticateAccountCommand(email, password),
                cancellationToken);
            if (!authenticated.IsSuccess)
            {
                if (WantsHtml(httpContext.Request))
                {
                    return Results.Redirect("/login?failed=1&returnUrl=" + Uri.EscapeDataString(returnUrl));
                }

                if (authenticated.Error.Code == AuthenticateAccountHandler.InvalidCredentials)
                {
                    return ProblemResults.Status(
                        httpContext,
                        StatusCodes.Status401Unauthorized,
                        authenticated.Error.Code);
                }

                return ProblemResults.From(httpContext, authenticated.Error);
            }

            var identity = new ClaimsIdentity(Scheme);
            identity.AddClaim(new Claim(Claims.Subject, authenticated.Value.Id.ToString()));
            await httpContext.SignInAsync(Scheme, new ClaimsPrincipal(identity));
            return Results.LocalRedirect(returnUrl);
        }

        private static bool WantsHtml(HttpRequest request)
        {
            string accept = request.Headers.Accept.ToString();
            return accept.Contains("text/html", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsLocal(string returnUrl)
        {
            if (returnUrl.Length == 0 || returnUrl[0] != '/')
            {
                return false;
            }

            if (returnUrl.Length > 1 && (returnUrl[1] == '/' || returnUrl[1] == '\\'))
            {
                return false;
            }

            return true;
        }
    }
}