using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using Contact.Application;
using Contact.Application.Ports;

namespace Contact.Api.Endpoints
{
    public sealed class InquiryIdempotencyFilter : IEndpointFilter
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
        {
            HttpContext http = context.HttpContext;
            if (!TryKey(http, out string key))
            {
                return ProblemResults.Status(http, StatusCodes.Status400BadRequest, "contact.idempotency.required");
            }

            CancellationToken cancellationToken = http.RequestAborted;
            string hash = Hash(context);
            IIdempotencyStore store = http.RequestServices.GetRequiredService<IIdempotencyStore>();
            await using IIdempotencyLock lease = await store.AcquireAsync(Scope(http), key, cancellationToken);
            if (lease.Existing is IdempotencyEntry stored)
            {
                return await ReplayAsync(http, lease, stored, hash, cancellationToken);
            }

            Captured captured = await RunAsync(http, context, next);
            if (Remember(captured.StatusCode))
            {
                await lease.SaveAsync(
                    new IdempotencyEntry(captured.StatusCode, captured.Body, captured.ContentType, null, hash),
                    cancellationToken);
            }

            await captured.WriteAsync(cancellationToken);
            return Results.Empty;
        }

        private static bool TryKey(HttpContext http, out string key)
        {
            key = "";
            if (http.Request.Headers["Idempotency-Key"].Count != 1)
            {
                return false;
            }

            string candidate = http.Request.Headers["Idempotency-Key"].ToString().Trim();
            if (candidate.Length is 0 or > 200)
            {
                return false;
            }

            key = candidate;
            return true;
        }

        private static string Scope(HttpContext http)
        {
            InquiryScope? scope = http.GetEndpoint()?.Metadata.GetMetadata<InquiryScope>();
            if (scope is null)
            {
                throw new InvalidOperationException("Brak zakresu idempotencji.");
            }

            return scope.Name;
        }

        private static string Hash(EndpointFilterInvocationContext context)
        {
            foreach (object? argument in context.Arguments)
            {
                if (argument is IInquiryBody body)
                {
                    byte[] json = JsonSerializer.SerializeToUtf8Bytes(body, body.GetType(), Json);
                    return Convert.ToHexString(SHA256.HashData(json));
                }
            }

            return Convert.ToHexString(SHA256.HashData("{}"u8));
        }

        private static async Task<object?> ReplayAsync(
            HttpContext http,
            IIdempotencyLock lease,
            IdempotencyEntry stored,
            string hash,
            CancellationToken cancellationToken)
        {
            await lease.CompleteAsync(cancellationToken);
            if (!string.Equals(stored.RequestHash, hash, StringComparison.Ordinal))
            {
                return ProblemResults.Status(http, StatusCodes.Status409Conflict, "contact.idempotency.mismatch");
            }

            http.Response.StatusCode = stored.StatusCode;
            http.Response.Headers["Idempotent-Replayed"] = "true";
            if (!string.IsNullOrWhiteSpace(stored.ContentType))
            {
                http.Response.ContentType = stored.ContentType;
            }

            if (stored.Body.Length > 0)
            {
                await http.Response.WriteAsync(stored.Body, cancellationToken);
            }

            return Results.Empty;
        }

        private static async Task<Captured> RunAsync(HttpContext http, EndpointFilterInvocationContext context, EndpointFilterDelegate next)
        {
            System.IO.Stream original = http.Response.Body;
            using var buffer = new MemoryStream();
            http.Response.Body = buffer;
            try
            {
                object? result = await next(context);
                if (result is IResult httpResult)
                {
                    await httpResult.ExecuteAsync(http);
                }

                return new Captured(http.Response.StatusCode, buffer.ToArray(), http.Response.ContentType, original);
            }
            finally
            {
                http.Response.Body = original;
            }
        }

        private static bool Remember(int statusCode)
        {
            if (statusCode is >= 200 and < 300)
            {
                return true;
            }

            return statusCode is >= 400 and < 500;
        }

        private sealed class Captured(int statusCode, byte[] bytes, string? contentType, System.IO.Stream original)
        {
            public int StatusCode { get; } = statusCode;

            public string Body { get; } = Encoding.UTF8.GetString(bytes);

            public string? ContentType { get; } = contentType;

            public Task WriteAsync(CancellationToken cancellationToken)
            {
                if (bytes.Length == 0)
                {
                    return Task.CompletedTask;
                }

                return original.WriteAsync(bytes, cancellationToken).AsTask();
            }
        }
    }
}