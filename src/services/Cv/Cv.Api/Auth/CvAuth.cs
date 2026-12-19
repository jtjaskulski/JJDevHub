using Cv.Api.Endpoints;
using Cv.Application.Ports;

using JJDevHub.Auth;

using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace Cv.Api.Auth
{
    public static class CvAuth
    {
        public static void Add(WebApplicationBuilder builder)
        {
            string authority = Required(builder.Configuration["Auth:Authority"], "Auth:Authority");
            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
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
                });
            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(AuthRules.Owner, policy =>
                {
                    policy.RequireAuthenticatedUser();
                    policy.RequireClaim(AuthRules.Role, AuthRules.Owner);
                });
            });
            builder.Services.AddScoped<ICurrentActor, HttpCurrentActor>();
        }

        public static void Use(WebApplication app)
        {
            app.UseAuthentication();
            app.Use(async (context, next) =>
            {
                string header = context.Request.Headers.Authorization.ToString();
                bool authenticated = context.User.Identity?.IsAuthenticated == true;
                if (header.Length > 0 && !authenticated)
                {
                    await ProblemResults.Status(context, StatusCodes.Status401Unauthorized, "cv.token.invalid")
                        .ExecuteAsync(context);
                    return;
                }

                if (authenticated && context.User.FindFirst(AuthRules.Role)?.Value != AuthRules.Owner && IsWrite(context.Request.Method))
                {
                    await ProblemResults.Status(context, StatusCodes.Status403Forbidden, "cv.owner.required")
                        .ExecuteAsync(context);
                    return;
                }

                await next(context);
            });
            app.UseAuthorization();
        }

        private static bool IsWrite(string method)
        {
            return HttpMethods.IsPost(method) || HttpMethods.IsPut(method);
        }

        private static string Required(string? value, string key)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException($"Brak {key}.");
            }

            return value;
        }
    }
}