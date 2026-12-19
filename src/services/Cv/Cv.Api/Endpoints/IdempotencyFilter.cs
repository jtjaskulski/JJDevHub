using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using Cv.Application;
using Cv.Application.Ports;

namespace Cv.Api.Endpoints
{
    public sealed class IdempotencyFilter : IEndpointFilter
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
        {
            HttpContext httpContext = context.HttpContext;
            if (!TryReadKey(httpContext, out string key))
            {
                return ProblemResults.Status(httpContext, StatusCodes.Status400BadRequest, "cv.idempotency.required");
            }

            IdempotencyScope? scope = httpContext.GetEndpoint()?.Metadata.GetMetadata<IdempotencyScope>();
            if (scope is null)
            {
                throw new InvalidOperationException("Brak zakresu idempotencji.");
            }

            CancellationToken cancellationToken = httpContext.RequestAborted;
            string hash = HashRequest(context, scope);
            IIdempotencyStore store = httpContext.RequestServices.GetRequiredService<IIdempotencyStore>();
            await using IIdempotencyLock lease = await store.AcquireAsync(scope.Name, key, cancellationToken);
            if (lease.Existing is IdempotencyEntry existing)
            {
                await lease.CompleteAsync(cancellationToken);
                return await ReplayAsync(httpContext, existing, hash, cancellationToken);
            }

            CapturedResponse captured = await CaptureAsync(context, next);
            if (IsRemembered(captured.StatusCode))
            {
                await lease.SaveAsync(
                    new IdempotencyEntry(
                        captured.StatusCode,
                        captured.Body,
                        captured.ContentType,
                        captured.Location,
                        captured.ETag,
                        hash),
                    cancellationToken);
            }

            await captured.WriteAsync(cancellationToken);
            return Results.Empty;
        }

        private static bool TryReadKey(HttpContext httpContext, out string key)
        {
            key = "";
            if (httpContext.Request.Headers["Idempotency-Key"].Count != 1)
            {
                return false;
            }

            string candidate = httpContext.Request.Headers["Idempotency-Key"].ToString().Trim();
            if (candidate.Length is 0 or > 200)
            {
                return false;
            }

            key = candidate;
            return true;
        }

        private static string HashRequest(EndpointFilterInvocationContext context, IdempotencyScope scope)
        {
            foreach (object? argument in context.Arguments)
            {
                if (argument is IIdempotentRequest request)
                {
                    byte[] json = JsonSerializer.SerializeToUtf8Bytes(request, request.GetType(), Json);
                    return Convert.ToHexString(SHA256.HashData(Material(json, context.HttpContext, scope)));
                }
            }

            throw new InvalidOperationException("Brak ciała idempotencji.");
        }

        private static byte[] Material(byte[] json, HttpContext httpContext, IdempotencyScope scope)
        {
            if (scope.RouteValue is null)
            {
                return json;
            }

            if (!httpContext.Request.RouteValues.TryGetValue(scope.RouteValue, out object? raw) || raw is null)
            {
                throw new InvalidOperationException("Brak wartości trasy idempotencji.");
            }

            string route = raw as string ?? raw.ToString() ?? "";
            if (route.Length == 0)
            {
                throw new InvalidOperationException("Brak wartości trasy idempotencji.");
            }

            byte[] suffix = Encoding.UTF8.GetBytes("\n" + route);
            byte[] material = new byte[json.Length + suffix.Length];
            Buffer.BlockCopy(json, 0, material, 0, json.Length);
            Buffer.BlockCopy(suffix, 0, material, json.Length, suffix.Length);
            return material;
        }

        private static async Task<IResult> ReplayAsync(
            HttpContext httpContext,
            IdempotencyEntry existing,
            string hash,
            CancellationToken cancellationToken)
        {
            if (!string.Equals(existing.RequestHash, hash, StringComparison.Ordinal))
            {
                return ProblemResults.Status(httpContext, StatusCodes.Status409Conflict, "cv.idempotency.mismatch");
            }

            httpContext.Response.StatusCode = existing.StatusCode;
            httpContext.Response.Headers["Idempotent-Replayed"] = "true";
            if (!string.IsNullOrWhiteSpace(existing.Location))
            {
                httpContext.Response.Headers.Location = existing.Location;
            }

            if (!string.IsNullOrWhiteSpace(existing.ETag))
            {
                httpContext.Response.Headers.ETag = existing.ETag;
            }

            if (!string.IsNullOrWhiteSpace(existing.ContentType))
            {
                httpContext.Response.ContentType = existing.ContentType;
            }

            if (existing.Body.Length > 0)
            {
                await httpContext.Response.WriteAsync(existing.Body, cancellationToken);
            }

            return Results.Empty;
        }

        private static async Task<CapturedResponse> CaptureAsync(
            EndpointFilterInvocationContext context,
            EndpointFilterDelegate next)
        {
            HttpContext httpContext = context.HttpContext;
            Stream original = httpContext.Response.Body;
            using var buffer = new MemoryStream();
            httpContext.Response.Body = buffer;
            try
            {
                object? result = await next(context);
                if (result is IResult httpResult)
                {
                    await httpResult.ExecuteAsync(httpContext);
                }
                else if (result is not null)
                {
                    throw new InvalidOperationException("Endpoint zapisu zwraca IResult.");
                }

                return new CapturedResponse(
                    httpContext.Response.StatusCode,
                    Encoding.UTF8.GetString(buffer.ToArray()),
                    httpContext.Response.ContentType,
                    Header(httpContext.Response.Headers.Location.ToString()),
                    Header(httpContext.Response.Headers.ETag.ToString()),
                    original);
            }
            finally
            {
                httpContext.Response.Body = original;
            }
        }

        private static string? Header(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            return value;
        }

        private static bool IsRemembered(int statusCode)
        {
            if (statusCode is >= 200 and < 300)
            {
                return true;
            }

            return statusCode is >= 400 and < 500;
        }

        private sealed class CapturedResponse
        {
            private readonly Stream _original;

            public CapturedResponse(
                int statusCode,
                string body,
                string? contentType,
                string? location,
                string? etag,
                Stream original)
            {
                StatusCode = statusCode;
                Body = body;
                ContentType = contentType;
                Location = location;
                ETag = etag;
                _original = original;
            }

            public int StatusCode { get; }

            public string Body { get; }

            public string? ContentType { get; }

            public string? Location { get; }

            public string? ETag { get; }

            public async Task WriteAsync(CancellationToken cancellationToken)
            {
                if (Body.Length == 0)
                {
                    return;
                }

                byte[] bytes = Encoding.UTF8.GetBytes(Body);
                await _original.WriteAsync(bytes, cancellationToken);
            }
        }
    }
}