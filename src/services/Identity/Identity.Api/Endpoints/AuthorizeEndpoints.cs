using System.Security.Claims;

using Identity.Application.Ports;
using Identity.Domain;
using Identity.Infrastructure.OpenIddict;

using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;

using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;

using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Identity.Api.Endpoints
{
    public static class AuthorizeEndpoints
    {
        public static void Map(WebApplication app)
        {
            app.MapMethods("/connect/authorize", [HttpMethods.Get, HttpMethods.Post], AuthorizeAsync);
        }

        private static async Task<IResult> AuthorizeAsync(
            HttpContext httpContext,
            IAccountRepository accounts,
            CancellationToken cancellationToken)
        {
            OpenIddictRequest? request = httpContext.GetOpenIddictServerRequest();
            if (request is null)
            {
                return ProblemResults.Status(httpContext, StatusCodes.Status400BadRequest, "identity.authorize.missing");
            }

            AuthenticateResult cookie = await httpContext.AuthenticateAsync(LoginEndpoints.Scheme);
            if (cookie.Succeeded && cookie.Principal is not null)
            {
                Account? account = await FindAccountAsync(accounts, cookie.Principal, cancellationToken);
                if (account is not null)
                {
                    ClaimsPrincipal principal = AccountClaims.Create(account, request.GetScopes());
                    return Results.SignIn(
                        principal,
                        authenticationScheme: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
                }
            }

            string returnUrl = httpContext.Request.Path.ToString() + httpContext.Request.QueryString.ToString();
            return Results.Redirect("/account/login?returnUrl=" + Uri.EscapeDataString(returnUrl));
        }

        private static async Task<Account?> FindAccountAsync(
            IAccountRepository accounts,
            ClaimsPrincipal principal,
            CancellationToken cancellationToken)
        {
            string subject = principal.FindFirst(Claims.Subject)?.Value ?? "";
            if (!Guid.TryParse(subject, out Guid accountId))
            {
                return null;
            }

            return await accounts.FindByIdAsync(accountId, cancellationToken);
        }
    }
}