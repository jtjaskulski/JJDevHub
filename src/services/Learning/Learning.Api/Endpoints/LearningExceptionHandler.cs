using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Extensions.Logging;

namespace Learning.Api.Endpoints
{
    public sealed class LearningExceptionHandler(ILogger<LearningExceptionHandler> logger) : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            logger.LogError(exception, "learning.unhandled");
            if (httpContext.Response.HasStarted)
            {
                return true;
            }

            if (exception is BadHttpRequestException badRequest)
            {
                await ProblemResults.Status(httpContext, badRequest.StatusCode, "learning.request.malformed")
                    .ExecuteAsync(httpContext);
                return true;
            }

            await ProblemResults.Status(httpContext, StatusCodes.Status500InternalServerError, "learning.unhandled")
                .ExecuteAsync(httpContext);
            return true;
        }
    }
}