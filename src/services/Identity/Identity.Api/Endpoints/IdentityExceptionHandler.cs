using Microsoft.AspNetCore.Diagnostics;

namespace Identity.Api.Endpoints
{
    public sealed class IdentityExceptionHandler(ILogger<IdentityExceptionHandler> logger) : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            logger.LogError("identity.unhandled {ExceptionType}", exception.GetType().Name);
            if (httpContext.Response.HasStarted)
            {
                return true;
            }

            cancellationToken.ThrowIfCancellationRequested();
            if (exception is BadHttpRequestException badRequest)
            {
                await ProblemResults.Status(httpContext, badRequest.StatusCode, "identity.request.malformed")
                    .ExecuteAsync(httpContext);
                return true;
            }

            await ProblemResults.Status(httpContext, StatusCodes.Status500InternalServerError, "identity.unhandled")
                .ExecuteAsync(httpContext);
            return true;
        }
    }
}