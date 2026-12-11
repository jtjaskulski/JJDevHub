using Identity.Infrastructure.Persistence;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;

using OpenIddict.Abstractions;

using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Identity.Infrastructure.OpenIddict
{
    public static class OpenIddictSetup
    {
        public static readonly TimeSpan AccessTokenLifetime = TimeSpan.FromMinutes(15);

        public static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(14);

        public static IServiceCollection AddIdentityOpenIddict(
            this IServiceCollection services,
            IHostEnvironment environment,
            IConfiguration configuration)
        {
            (bool ephemeral, SecurityKey? signing, SecurityKey? encryption) = SigningKeys.Load(environment, configuration);
            services.AddOpenIddict()
                .AddCore(options =>
                {
                    options.UseEntityFrameworkCore()
                        .UseDbContext<IdentityDbContext>();
                })
                .AddServer(options =>
                {
                    ConfigureServer(options, ephemeral, signing, encryption, configuration);
                });
            services.AddHostedService<OpenIddictClientSeed>();
            return services;
        }

        private static void ConfigureServer(
            OpenIddictServerBuilder options,
            bool ephemeral,
            SecurityKey? signing,
            SecurityKey? encryption,
            IConfiguration configuration)
        {
            string? issuer = configuration["Auth:Issuer"];
            if (!string.IsNullOrWhiteSpace(issuer))
            {
                options.SetIssuer(new Uri(issuer));
            }

            options.SetAuthorizationEndpointUris("connect/authorize");
            options.SetTokenEndpointUris("connect/token");
            options.SetJsonWebKeySetEndpointUris(".well-known/jwks.json");
            options.AllowAuthorizationCodeFlow();
            options.AllowRefreshTokenFlow();
            options.RequireProofKeyForCodeExchange();
            options.SetAccessTokenLifetime(AccessTokenLifetime);
            options.SetRefreshTokenLifetime(RefreshTokenLifetime);
            options.SetRefreshTokenReuseLeeway(TimeSpan.Zero);
            options.DisableAccessTokenEncryption();
            options.RegisterScopes(Scopes.OpenId, Scopes.Profile, Scopes.Email, Scopes.Roles, Scopes.OfflineAccess);
            options.Configure(static server => server.CodeChallengeMethods.Remove(CodeChallengeMethods.Plain));
            if (ephemeral)
            {
                options.AddEphemeralSigningKey();
                options.AddEphemeralEncryptionKey();
            }
            else
            {
                if (signing is null || encryption is null)
                {
                    throw new InvalidOperationException("Brak klucza podpisu Identity.");
                }

                options.AddSigningKey(signing);
                options.AddEncryptionKey(encryption);
            }

            options.UseAspNetCore()
                .DisableTransportSecurityRequirement()
                .EnableAuthorizationEndpointPassthrough();
        }
    }
}