using JJDevHub.Auth;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace Identity.Api.Auth
{
    public static class IdentityAuth
    {
        public static void Add(WebApplicationBuilder builder)
        {
            string authority = RequiredAuthority(builder.Configuration);
            builder.Services.AddAuthentication()
                .AddJwtBearer(options => Apply(options, authority));
            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(AuthRules.Owner, policy =>
                {
                    policy.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme);
                    policy.RequireAuthenticatedUser();
                    policy.RequireClaim(AuthRules.Role, AuthRules.Owner);
                });
            });
            builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, InviteAuthorizationResult>();
        }

        private static void Apply(JwtBearerOptions options, string authority)
        {
            options.Authority = authority;
            options.Audience = AuthRules.Audience;
            options.RequireHttpsMetadata = false;
            options.MapInboundClaims = false;
            options.TokenValidationParameters.ValidateIssuer = true;
            options.TokenValidationParameters.ValidateAudience = true;
            options.TokenValidationParameters.ValidateLifetime = true;
            options.TokenValidationParameters.ValidAudience = AuthRules.Audience;
            options.TokenValidationParameters.ClockSkew = AuthRules.ClockSkew;
            options.TokenValidationParameters.NameClaimType = AuthRules.Subject;
            options.TokenValidationParameters.RoleClaimType = AuthRules.Role;
        }

        private static string RequiredAuthority(IConfiguration configuration)
        {
            string? authority = configuration["Auth:Authority"];
            if (string.IsNullOrWhiteSpace(authority))
            {
                throw new InvalidOperationException("Brak Auth:Authority.");
            }

            return authority;
        }
    }
}