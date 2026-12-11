using System.Security.Claims;

using Identity.Domain;

using Microsoft.IdentityModel.Tokens;

using OpenIddict.Abstractions;

using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Identity.Infrastructure.OpenIddict
{
    public static class AccountClaims
    {
        public const string Audience = "jjdevhub";

        public static ClaimsPrincipal Create(Account account, IEnumerable<string> scopes)
        {
            var identity = new ClaimsIdentity(
                authenticationType: TokenValidationParameters.DefaultAuthenticationType,
                nameType: Claims.Name,
                roleType: Claims.Role);
            identity.SetClaim(Claims.Subject, account.Id.ToString());
            identity.SetClaim(Claims.Email, account.Email);
            identity.SetClaim(Claims.Role, account.Role);
            identity.SetScopes(scopes);
            identity.SetAudiences(Audience);
            identity.SetDestinations(claim => DestinationsOf(identity, claim));
            return new ClaimsPrincipal(identity);
        }

        private static IEnumerable<string> DestinationsOf(ClaimsIdentity identity, Claim claim)
        {
            if (claim.Type == Claims.Email && !identity.HasScope(Scopes.Email))
            {
                yield break;
            }

            if (claim.Type == Claims.Role && !identity.HasScope(Scopes.Roles))
            {
                yield break;
            }

            yield return Destinations.AccessToken;
        }
    }
}