using JJDevHub.Auth;

using Learning.Application.Ports;

using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace Learning.Api.Auth
{
    public static class LearningAuth
    {
        public const string Assistant = "assistant";

        public static void Add(WebApplicationBuilder builder)
        {
            string authority = RequiredAuthority(builder.Configuration);
            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options => Apply(options, authority));
            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(AuthRules.Owner, policy =>
                {
                    policy.RequireAuthenticatedUser();
                    policy.RequireClaim(AuthRules.Role, AuthRules.Owner);
                });
                options.AddPolicy(AuthRules.Student, policy =>
                {
                    policy.RequireAuthenticatedUser();
                    policy.RequireClaim(AuthRules.Role, AuthRules.Student);
                });
                options.AddPolicy(Assistant, policy =>
                {
                    policy.RequireAuthenticatedUser();
                    policy.RequireRole(AuthRules.Student, AuthRules.Owner);
                });
            });
            builder.Services.AddScoped<ICurrentActor, HttpCurrentActor>();
        }

        public static void Use(WebApplication app)
        {
            app.UseAuthentication();
            app.Use(async (context, next) =>
            {
                if (Reject(context))
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return;
                }

                await next(context);
            });
            app.UseAuthorization();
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

        private static bool Reject(HttpContext context)
        {
            string header = context.Request.Headers.Authorization.ToString();
            bool authenticated = context.User.Identity?.IsAuthenticated == true;
            return header.Length > 0 && !authenticated;
        }
    }
}