using Contact.Api.Endpoints;
using Contact.Api.Stream;
using Contact.Application.Ports;

using JJDevHub.Auth;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace Contact.Api.Auth
{
    public static class ContactAuth
    {
        public static void Add(WebApplicationBuilder builder)
        {
            string authority = Required(builder.Configuration["Auth:Authority"]);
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
                    options.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = context =>
                        {
                            string header = context.Request.Headers.Authorization.ToString();
                            if (header.Length > 0 || !InquiryPaths.IsStream(context.Request.Path))
                            {
                                return Task.CompletedTask;
                            }

                            string token = context.Request.Query["access_token"].ToString();
                            if (!string.IsNullOrWhiteSpace(token))
                            {
                                context.Token = token;
                            }

                            return Task.CompletedTask;
                        },
                    };
                });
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
            });
            builder.Services.AddScoped<ICurrentActor, HttpCurrentActor>();
            builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, StudentInquiryForbidden>();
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
                    await ProblemResults.Status(context, StatusCodes.Status401Unauthorized, "contact.token.invalid")
                        .ExecuteAsync(context);
                    return;
                }

                await next(context);
            });
            app.UseAuthorization();
        }

        private static string Required(string? authority)
        {
            if (string.IsNullOrWhiteSpace(authority))
            {
                throw new InvalidOperationException("Brak Auth:Authority.");
            }

            return authority;
        }
    }
}