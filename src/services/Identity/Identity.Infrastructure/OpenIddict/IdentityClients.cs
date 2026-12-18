using OpenIddict.Abstractions;

using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Identity.Infrastructure.OpenIddict
{
    internal static class IdentityClients
    {
        internal const string Web = "jjdevhub-web";

        internal const string Mobile = "jjdevhub-mobile";

        internal const string WebRedirect = "http://localhost:5173/callback";

        internal const string WebProductionRedirect = "https://hub.jjdevhub.com/callback";

        internal const string MobileRedirect = "jjdevhub://callback";

        internal static OpenIddictApplicationDescriptor WebClient()
        {
            return Client(Web, WebRedirect, WebProductionRedirect);
        }

        internal static OpenIddictApplicationDescriptor MobileClient()
        {
            return Client(Mobile, MobileRedirect);
        }

        private static OpenIddictApplicationDescriptor Client(string clientId, params string[] redirects)
        {
            var descriptor = new OpenIddictApplicationDescriptor
            {
                ClientId = clientId,
                ClientType = ClientTypes.Public,
                ConsentType = ConsentTypes.Implicit,
                Permissions =
                {
                    Permissions.Endpoints.Authorization,
                    Permissions.Endpoints.Token,
                    Permissions.GrantTypes.AuthorizationCode,
                    Permissions.GrantTypes.RefreshToken,
                    Permissions.ResponseTypes.Code,
                    Permissions.Prefixes.Scope + Scopes.OpenId,
                    Permissions.Prefixes.Scope + Scopes.OfflineAccess,
                    Permissions.Scopes.Profile,
                    Permissions.Scopes.Email,
                    Permissions.Scopes.Roles,
                },
                Requirements =
                {
                    Requirements.Features.ProofKeyForCodeExchange,
                },
            };
            foreach (string redirect in redirects)
            {
                descriptor.RedirectUris.Add(new Uri(redirect));
            }

            return descriptor;
        }
    }
}