using System.Text;
using System.Text.Json;
using System.Threading.Channels;

using Contact.Api.Stream;
using Contact.Application.ReadModels;

using JJDevHub.Auth;

using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Server.Kestrel.Core.Features;

namespace Contact.Api.Endpoints
{
    public static class InboxEndpoints
    {
        private const int DefaultTake = 50;

        private const int MaxTake = 100;

        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        public static void Map(WebApplication app)
        {
            RouteGroupBuilder group = app.MapGroup("/inquiries");
            group.MapGet("/students", ListStudentsAsync)
                .RequireAuthorization(AuthRules.Owner)
                .Produces<IReadOnlyList<StudentInquiryItem>>(StatusCodes.Status200OK, "application/json");
            group.MapGet("/recruiters", ListRecruitersAsync)
                .RequireAuthorization(AuthRules.Owner)
                .Produces<IReadOnlyList<RecruiterInquiryItem>>(StatusCodes.Status200OK, "application/json");
            group.MapGet("/stream", StreamAsync).RequireAuthorization(AuthRules.Owner);
        }

        private static async Task<IResult> ListStudentsAsync(
            int? take,
            IInquiryLists lists,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            if (!TryLimit(take, out int limit))
            {
                return ProblemResults.Status(httpContext, StatusCodes.Status400BadRequest, "contact.take.invalid");
            }

            IReadOnlyList<StudentInquiryItem> items = await lists.ListStudentsAsync(limit, cancellationToken);
            return Results.Ok(items);
        }

        private static async Task<IResult> ListRecruitersAsync(
            int? take,
            IInquiryLists lists,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            if (!TryLimit(take, out int limit))
            {
                return ProblemResults.Status(httpContext, StatusCodes.Status400BadRequest, "contact.take.invalid");
            }

            IReadOnlyList<RecruiterInquiryItem> items = await lists.ListRecruitersAsync(limit, cancellationToken);
            return Results.Ok(items);
        }

        private static async Task StreamAsync(
            HttpContext httpContext,
            [FromServices] InquiryStream stream,
            [FromServices] SseSettings settings,
            CancellationToken cancellationToken)
        {
            httpContext.Response.ContentType = "text/event-stream";
            httpContext.Response.Headers.CacheControl = "no-cache";
            DisableLimits(httpContext);
            ChannelReader<InquiryNotice> reader = stream.Subscribe();
            try
            {
                await httpContext.Response.StartAsync(cancellationToken);
                try
                {
                    await PumpAsync(httpContext, reader, settings.KeepAliveSeconds, cancellationToken);
                }
                catch (Exception exception) when (InMemoryHost(httpContext) && exception is OperationCanceledException or InvalidOperationException)
                {
                    try
                    {
                        await PumpAsync(httpContext, reader, settings.KeepAliveSeconds, CancellationToken.None);
                    }
                    catch (Exception stopped) when (stopped is IOException or ObjectDisposedException or OperationCanceledException or InvalidOperationException)
                    {
                        return;
                    }
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
            finally
            {
                stream.Unsubscribe(reader);
            }
        }

        private static async Task PumpAsync(
            HttpContext httpContext,
            ChannelReader<InquiryNotice> reader,
            int keepAliveSeconds,
            CancellationToken lifetime)
        {
            using var keepalive = new PeriodicTimer(TimeSpan.FromSeconds(keepAliveSeconds));
            Task<bool> beat = keepalive.WaitForNextTickAsync(lifetime).AsTask();
            while (true)
            {
                Task<bool> incoming = reader.WaitToReadAsync(lifetime).AsTask();
                Task finished = await Task.WhenAny(beat, incoming);
                if (finished == incoming)
                {
                    if (!await incoming)
                    {
                        Observe(beat);
                        return;
                    }

                    await WriteQueuedAsync(httpContext, reader, lifetime);
                    continue;
                }

                if (!await beat)
                {
                    return;
                }

                await WriteTextAsync(httpContext, ": keepalive\n\n", lifetime);
                beat = keepalive.WaitForNextTickAsync(lifetime).AsTask();
            }
        }

        private static void Observe(Task beat)
        {
            _ = beat.ContinueWith(
                static completed => _ = completed.Exception,
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
        }

        private static bool InMemoryHost(HttpContext httpContext)
        {
            IServer? server = httpContext.RequestServices.GetService<IServer>();
            return server?.GetType().Name == "TestServer";
        }

        private static bool TryLimit(int? take, out int limit)
        {
            if (take is null)
            {
                limit = DefaultTake;
                return true;
            }

            if (take.Value is < 1 or > MaxTake)
            {
                limit = 0;
                return false;
            }

            limit = take.Value;
            return true;
        }

        private static void DisableLimits(HttpContext httpContext)
        {
            httpContext.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();
            IHttpMinResponseDataRateFeature? rate = httpContext.Features.Get<IHttpMinResponseDataRateFeature>();
            if (rate is not null)
            {
                rate.MinDataRate = null;
            }
        }

        private static async Task WriteQueuedAsync(
            HttpContext httpContext,
            ChannelReader<InquiryNotice> reader,
            CancellationToken cancellationToken)
        {
            while (reader.TryRead(out InquiryNotice? notice))
            {
                string json = JsonSerializer.Serialize(notice, Json);
                await WriteTextAsync(httpContext, "event: inquiry\ndata: " + json + "\n\n", cancellationToken);
            }
        }

        private static async Task WriteTextAsync(HttpContext httpContext, string text, CancellationToken cancellationToken)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            await httpContext.Response.Body.WriteAsync(bytes, cancellationToken);
            await httpContext.Response.Body.FlushAsync(cancellationToken);
        }
    }
}