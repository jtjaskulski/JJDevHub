using System.Globalization;
using System.Net;
using System.Threading.RateLimiting;

using JJDevHub.Auth;

using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;

namespace JJDevHub.Gateway.Security
{
    public static class GatewayHardening
    {
        private const string AuthPolicy = "auth";

        private const string AssistantPolicy = "assistant";

        private const string WebPolicy = "web";

        private const string AuthPermitLimitKey = "Hardening:AuthPermitLimit";

        private const string AuthWindowSecondsKey = "Hardening:AuthWindowSeconds";

        private const string AssistantPermitLimitKey = "Hardening:AssistantPermitLimit";

        private const string AssistantWindowSecondsKey = "Hardening:AssistantWindowSeconds";

        private const string MaxRequestBodyBytesKey = "Hardening:MaxRequestBodyBytes";

        private const string HstsMaxAgeDaysKey = "Hardening:HstsMaxAgeDays";

        private const string AllowedOriginsKey = "Hardening:AllowedOrigins";

        private const string TrustedProxiesKey = "Hardening:TrustedProxies";

        private const int SecondsPerDay = 86400;

        public static void Add(WebApplicationBuilder builder)
        {
            long maxBytes = RequiredPositiveLong(builder.Configuration, MaxRequestBodyBytesKey);
            builder.WebHost.ConfigureKestrel(server =>
            {
                server.AddServerHeader = false;
                server.Limits.MaxRequestBodySize = maxBytes;
            });
            AddForwardedHeaders(builder);
            AddCorsPolicy(builder);
            AddLimiters(builder);
        }

        public static void UseTransport(WebApplication app)
        {
            int maxAgeSeconds = HstsMaxAgeSeconds(app.Configuration);
            long maxBytes = RequiredPositiveLong(app.Configuration, MaxRequestBodyBytesKey);
            UseSecurityHeaders(app, maxAgeSeconds);
            UseBodyLimit(app, maxBytes);
            app.UseForwardedHeaders();
            app.UseCors(WebPolicy);
            app.UseRouting();
        }

        public static void UseLimiter(WebApplication app)
        {
            app.Use(AttachAndContinue);
            app.UseRateLimiter();
        }

        private static void AddForwardedHeaders(WebApplicationBuilder builder)
        {
            IPAddress[] proxies = RequiredProxies(builder.Configuration);
            builder.Services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
                options.ForwardLimit = 1;
                options.KnownIPNetworks.Clear();
                options.KnownProxies.Clear();
                foreach (IPAddress proxy in proxies)
                {
                    options.KnownProxies.Add(proxy);
                }
            });
        }

        private static void AddCorsPolicy(WebApplicationBuilder builder)
        {
            string[] origins = RequiredList(builder.Configuration, AllowedOriginsKey);
            builder.Services.AddCors(options =>
            {
                options.AddPolicy(WebPolicy, policy =>
                {
                    policy.WithOrigins(origins)
                        .WithMethods(HttpMethods.Get, HttpMethods.Post, HttpMethods.Put, HttpMethods.Delete)
                        .WithHeaders(
                            "Authorization",
                            "Content-Type",
                            "Idempotency-Key",
                            "If-Match",
                            "Accept-Language")
                        .AllowCredentials();
                });
            });
        }

        private static void AddLimiters(WebApplicationBuilder builder)
        {
            int permitLimit = RequiredPositive(builder.Configuration, AuthPermitLimitKey);
            int windowSeconds = RequiredPositive(builder.Configuration, AuthWindowSecondsKey);
            int assistantPermit = RequiredPositive(builder.Configuration, AssistantPermitLimitKey);
            int assistantWindow = RequiredPositive(builder.Configuration, AssistantWindowSecondsKey);
            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.OnRejected = (rejected, _) =>
                {
                    int retryWindow = IsAssistantRequest(rejected.HttpContext) ? assistantWindow : windowSeconds;
                    WriteRetryAfter(rejected.HttpContext.Response, rejected.Lease, retryWindow);
                    return ValueTask.CompletedTask;
                };
                options.AddPolicy(AuthPolicy, context => AuthPartition(context, permitLimit, windowSeconds));
                options.AddPolicy(AssistantPolicy, context => AssistantPartition(context, assistantPermit, assistantWindow));
                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                {
                    if (IsAuthPath(context.Request.Path) && !HasAuthPolicy(context))
                    {
                        return AuthPartition(context, permitLimit, windowSeconds);
                    }

                    return RateLimitPartition.GetNoLimiter("open");
                });
            });
        }

        private static void UseSecurityHeaders(WebApplication app, int maxAgeSeconds)
        {
            app.Use(async (context, next) =>
            {
                context.Response.OnStarting(() =>
                {
                    ApplySecurityHeaders(context.Response, maxAgeSeconds);
                    return Task.CompletedTask;
                });
                await next(context);
            });
        }

        private static void UseBodyLimit(WebApplication app, long maxBytes)
        {
            app.Use(async (context, next) =>
            {
                if (context.Request.ContentLength is long size && size > maxBytes)
                {
                    context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
                    return;
                }

                await next(context);
            });
        }

        private static Task AttachAndContinue(HttpContext context, RequestDelegate next)
        {
            if (IsAssistantRequest(context))
            {
                AttachPolicy(context, AssistantPolicy);
                return next(context);
            }

            AttachAuthPolicy(context);
            return next(context);
        }

        private static void AttachAuthPolicy(HttpContext context)
        {
            if (!IsAuthPath(context.Request.Path))
            {
                return;
            }

            AttachPolicy(context, AuthPolicy);
        }

        private static void AttachPolicy(HttpContext context, string policyName)
        {
            if (context.GetEndpoint() is not RouteEndpoint route || route.RequestDelegate is not RequestDelegate requestDelegate)
            {
                return;
            }

            var metadata = new List<object>(route.Metadata.Count + 1);
            foreach (object item in route.Metadata)
            {
                if (item is EnableRateLimitingAttribute)
                {
                    continue;
                }

                metadata.Add(item);
            }

            metadata.Add(new EnableRateLimitingAttribute(policyName));
            context.SetEndpoint(new RouteEndpoint(
                requestDelegate,
                route.RoutePattern,
                route.Order,
                new EndpointMetadataCollection(metadata),
                route.DisplayName));
        }

        private static void ApplySecurityHeaders(HttpResponse response, int maxAgeSeconds)
        {
            response.Headers["X-Content-Type-Options"] = "nosniff";
            response.Headers["Referrer-Policy"] = "no-referrer";
            response.Headers["X-Frame-Options"] = "DENY";
            response.Headers["Strict-Transport-Security"] = "max-age=" + maxAgeSeconds.ToString(CultureInfo.InvariantCulture);
        }

        private static void WriteRetryAfter(HttpResponse response, RateLimitLease lease, int windowSeconds)
        {
            int seconds = windowSeconds;
            if (lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
            {
                seconds = (int)Math.Ceiling(retryAfter.TotalSeconds);
            }

            if (seconds < 1)
            {
                seconds = 1;
            }

            response.Headers["Retry-After"] = seconds.ToString(CultureInfo.InvariantCulture);
        }

        private static RateLimitPartition<string> AssistantPartition(HttpContext context, int permitLimit, int windowSeconds)
        {
            string? subject = context.User.FindFirst(AuthRules.Subject)?.Value;
            if (string.IsNullOrWhiteSpace(subject))
            {
                return RateLimitPartition.GetNoLimiter("assistant-anonymous");
            }

            return RateLimitPartition.GetFixedWindowLimiter(
                subject,
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = permitLimit,
                    Window = TimeSpan.FromSeconds(windowSeconds),
                    QueueLimit = 0,
                });
        }

        private static bool IsAssistantRequest(HttpContext context)
        {
            if (!HttpMethods.IsPost(context.Request.Method))
            {
                return false;
            }

            string path = context.Request.Path.Value ?? "";
            return path.Equals("/learning/assistant/ask", StringComparison.OrdinalIgnoreCase);
        }

        private static RateLimitPartition<string> AuthPartition(HttpContext context, int permitLimit, int windowSeconds)
        {
            return RateLimitPartition.GetFixedWindowLimiter(
                ClientKey(context),
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = permitLimit,
                    Window = TimeSpan.FromSeconds(windowSeconds),
                    QueueLimit = 0,
                });
        }

        private static bool HasAuthPolicy(HttpContext context)
        {
            Endpoint? endpoint = context.GetEndpoint();
            if (endpoint is null)
            {
                return false;
            }

            EnableRateLimitingAttribute? policy = endpoint.Metadata.GetMetadata<EnableRateLimitingAttribute>();
            return policy is not null && policy.PolicyName == AuthPolicy;
        }

        private static bool IsAuthPath(PathString path)
        {
            if (path.StartsWithSegments("/connect"))
            {
                return true;
            }

            if (path.StartsWithSegments("/identity/register"))
            {
                return true;
            }

            if (path.StartsWithSegments("/identity/account"))
            {
                return true;
            }

            return path.StartsWithSegments("/contact/inquiries/recruiter");
        }

        private static string ClientKey(HttpContext context)
        {
            IPAddress? address = context.Connection.RemoteIpAddress;
            if (address is null)
            {
                return "unknown";
            }

            if (address.IsIPv4MappedToIPv6)
            {
                address = address.MapToIPv4();
            }

            return address.ToString();
        }

        private static int HstsMaxAgeSeconds(IConfiguration configuration)
        {
            int days = RequiredPositive(configuration, HstsMaxAgeDaysKey);
            return checked(days * SecondsPerDay);
        }

        private static int RequiredPositive(IConfiguration configuration, string key)
        {
            string? raw = configuration[key];
            if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) || value <= 0)
            {
                throw new InvalidOperationException("Brak " + key + ".");
            }

            return value;
        }

        private static long RequiredPositiveLong(IConfiguration configuration, string key)
        {
            string? raw = configuration[key];
            if (!long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out long value) || value <= 0)
            {
                throw new InvalidOperationException("Brak " + key + ".");
            }

            return value;
        }

        private static string[] RequiredList(IConfiguration configuration, string key)
        {
            string[]? values = configuration.GetSection(key).Get<string[]>();
            if (values is null || values.Length == 0)
            {
                throw new InvalidOperationException("Brak " + key + ".");
            }

            foreach (string value in values)
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new InvalidOperationException("Brak " + key + ".");
                }
            }

            return values;
        }

        private static IPAddress[] RequiredProxies(IConfiguration configuration)
        {
            string[] values = RequiredList(configuration, TrustedProxiesKey);
            var proxies = new IPAddress[values.Length];
            for (int index = 0; index < values.Length; index++)
            {
                if (!IPAddress.TryParse(values[index], out IPAddress? parsed))
                {
                    throw new InvalidOperationException("Brak " + TrustedProxiesKey + ".");
                }

                proxies[index] = parsed;
            }

            return proxies;
        }
    }
}