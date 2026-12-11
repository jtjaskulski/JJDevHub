using Microsoft.AspNetCore.Diagnostics;

namespace Cv.Api.Endpoints
{
    public sealed class CvExceptionHandler(ILogger<CvExceptionHandler> logger) : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            logger.LogError(exception, "cv.unhandled");
            if (httpContext.Response.HasStarted)
            {
                return true;
            }

            if (exception is BadHttpRequestException badRequest)
            {
                await ProblemResults.Status(httpContext, badRequest.StatusCode, "cv.request.malformed")
                    .ExecuteAsync(httpContext);
                return true;
            }

            await ProblemResults.Status(httpContext, StatusCodes.Status500InternalServerError, "cv.unhandled")
                .ExecuteAsync(httpContext);
            return true;
        }
    }
}