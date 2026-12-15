using System.Diagnostics;

using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Server.Kestrel.Core.Features;

namespace JJDevHub.Gateway.Stream
{
    public static class InquiryStreamForwarding
    {
        public const string Category = "JJDevHub.Access";

        public static void Use(WebApplication app)
        {
            app.Use(async (context, next) =>
            {
                bool stream = IsStream(context.Request.Path);
                if (stream)
                {
                    Prepare(context);
                    Redact(context);
                }

                try
                {
                    await next(context);
                }
                finally
                {
                    if (stream)
                    {
                        Redact(context);
                        Log(context);
                    }
                }
            });
        }

        private static bool IsStream(PathString path)
        {
            return path.Equals("/contact/inquiries/stream", StringComparison.OrdinalIgnoreCase);
        }

        private static void Prepare(HttpContext context)
        {
            context.Response.OnStarting(() =>
            {
                context.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();
                IHttpMinResponseDataRateFeature? rate = context.Features.Get<IHttpMinResponseDataRateFeature>();
                if (rate is not null)
                {
                    rate.MinDataRate = null;
                }

                return Task.CompletedTask;
            });
            context.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();
        }

        private static void Log(HttpContext context)
        {
            ILogger logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(Category);
            logger.LogInformation(
                "access {Method} {Path} {StatusCode}",
                Line(context.Request.Method.ToString()),
                Line(context.Request.Path.Value),
                context.Response.StatusCode);
        }

        private static string Line(string? value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "";
            }

            return value.Replace("\r", "").Replace("\n", "");
        }

        private static void Redact(HttpContext context)
        {
            Activity? activity = Activity.Current;
            if (activity is null)
            {
                return;
            }

            activity.SetTag("url.query", "");
            TrimQuery(activity, "url.full");
            TrimQuery(activity, "http.url");
        }

        private static void TrimQuery(Activity activity, string name)
        {
            if (activity.GetTagItem(name) is not string value)
            {
                return;
            }

            int query = value.IndexOf('?', StringComparison.Ordinal);
            if (query < 0)
            {
                return;
            }

            activity.SetTag(name, value[..query]);
        }
    }
}
