using JJDevHub.Auth;

using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace JJDevHub.Gateway.Auth
{
    public static class GatewayAuth
    {
        public static void Add(WebApplicationBuilder builder)
        {
            string authority = RequiredAuthority(builder.Configuration);
            _ = Prefixes(builder.Configuration);
            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options => Apply(options, authority));
            builder.Services.AddAuthorization();
        }

        public static void UseAuthentication(WebApplication app)
        {
            app.UseAuthentication();
        }

        public static void UseAuthorization(WebApplication app)
        {
            string[] prefixes = Prefixes(app.Configuration);
            app.Use(async (context, next) =>
            {
                if (Reject(context, prefixes))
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

        private static string[] Prefixes(IConfiguration configuration)
        {
            string[]? prefixes = configuration.GetSection("Auth:WritePrefixes").Get<string[]>();
            if (prefixes is null || prefixes.Length == 0)
            {
                throw new InvalidOperationException("Brak Auth:WritePrefixes.");
            }

            return prefixes;
        }

        private static bool Reject(HttpContext context, string[] prefixes)
        {
            string header = context.Request.Headers.Authorization.ToString();
            bool authenticated = context.User.Identity?.IsAuthenticated == true;
            if (header.Length > 0 && !authenticated)
            {
                return true;
            }

            return header.Length == 0 && IsCatalogWrite(context.Request, prefixes);
        }

        private static bool IsCatalogWrite(HttpRequest request, string[] prefixes)
        {
            if (!HttpMethods.IsPost(request.Method) && !HttpMethods.IsPut(request.Method))
            {
                return false;
            }

            if (IsLessonCompletion(request))
            {
                return false;
            }

            foreach (string prefix in prefixes)
            {
                if (request.Path.StartsWithSegments(prefix))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsLessonCompletion(HttpRequest request)
        {
            if (!HttpMethods.IsPost(request.Method))
            {
                return false;
            }

            string path = request.Path.Value ?? "";
            string[] parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 4)
            {
                return false;
            }

            return parts[0] == "learning"
                && parts[1] == "lessons"
                && parts[3] == "completion";
        }
    }
}