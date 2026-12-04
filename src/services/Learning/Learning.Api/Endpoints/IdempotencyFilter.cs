using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using Learning.Application;
using Learning.Application.Ports;

namespace Learning.Api.Endpoints
{
    public sealed class IdempotencyFilter : IEndpointFilter
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
        {
            HttpContext httpContext = context.HttpContext;
            if (httpContext.Response.StatusCode >= StatusCodes.Status400BadRequest)
            {
                return await next(context);
            }

            if (!TryReadKey(httpContext, out string key))
            {
                return ProblemResults.Status(httpContext, StatusCodes.Status400BadRequest, "learning.idempotency.required");
            }

            IdempotencyScope? scope = httpContext.GetEndpoint()?.Metadata.GetMetadata<IdempotencyScope>();
            if (scope is null)
            {
                throw new InvalidOperationException("Brak zakresu idempotencji.");
            }

            CancellationToken cancellationToken = httpContext.RequestAborted;
            string hash = HashRequest(context);
            IIdempotencyStore store = httpContext.RequestServices.GetRequiredService<IIdempotencyStore>();
            await using IIdempotencyLock lease = await store.AcquireAsync(scope.Name, key, cancellationToken);
            if (lease.Existing is IdempotencyEntry existing)
            {
                return await FinishExistingAsync(httpContext, lease, existing, hash, cancellationToken);
            }

            CapturedResponse captured = await CaptureAsync(context, next);
            if (IsRemembered(captured.StatusCode))
            {
                await lease.SaveAsync(
                    new IdempotencyEntry(captured.StatusCode, captured.Body, captured.ContentType, captured.Location, hash),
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

            string? raw = httpContext.Request.Headers["Idempotency-Key"].ToString();
            if (string.IsNullOrWhiteSpace(raw))
            {
                return false;
            }

            string candidate = raw.Trim();
            if (candidate.Length is 0 or > 200)
            {
                return false;
            }

            key = candidate;
            return true;
        }

        private static string HashRequest(EndpointFilterInvocationContext context)
        {
            foreach (object? argument in context.Arguments)
            {
                if (argument is IIdempotentRequest request)
                {
                    byte[] json = JsonSerializer.SerializeToUtf8Bytes(request, request.GetType(), Json);
                    return Convert.ToHexString(SHA256.HashData(json));
                }
            }

            throw new InvalidOperationException("Brak ciała idempotencji.");
        }

        private static async Task<object?> FinishExistingAsync(
            HttpContext httpContext,
            IIdempotencyLock lease,
            IdempotencyEntry existing,
            string hash,
            CancellationToken cancellationToken)
        {
            await lease.CompleteAsync(cancellationToken);
            if (!string.Equals(existing.RequestHash, hash, StringComparison.Ordinal))
            {
                return ProblemResults.Status(httpContext, StatusCodes.Status409Conflict, "learning.idempotency.mismatch");
            }

            httpContext.Response.StatusCode = existing.StatusCode;
            httpContext.Response.Headers["Idempotent-Replayed"] = "true";
            if (!string.IsNullOrWhiteSpace(existing.Location))
            {
                httpContext.Response.Headers.Location = existing.Location;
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

        private static async Task<CapturedResponse> CaptureAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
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

                string? location = httpContext.Response.Headers.Location.ToString();
                if (string.IsNullOrWhiteSpace(location))
                {
                    location = null;
                }

                return new CapturedResponse(
                    httpContext.Response.StatusCode,
                    Encoding.UTF8.GetString(buffer.ToArray()),
                    httpContext.Response.ContentType,
                    location,
                    original);
            }
            finally
            {
                httpContext.Response.Body = original;
            }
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

            public CapturedResponse(int statusCode, string body, string? contentType, string? location, Stream original)
            {
                StatusCode = statusCode;
                Body = body;
                ContentType = contentType;
                Location = location;
                _original = original;
            }

            public int StatusCode { get; }

            public string Body { get; }

            public string? ContentType { get; }

            public string? Location { get; }

            public Task WriteAsync(CancellationToken cancellationToken)
            {
                if (Body.Length == 0)
                {
                    return Task.CompletedTask;
                }

                byte[] bytes = Encoding.UTF8.GetBytes(Body);
                return _original.WriteAsync(bytes, 0, bytes.Length, cancellationToken);
            }
        }
    }
}