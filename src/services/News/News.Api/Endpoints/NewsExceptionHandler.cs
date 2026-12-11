using Microsoft.AspNetCore.Diagnostics;

namespace News.Api.Endpoints
{
    public sealed class NewsExceptionHandler(ILogger<NewsExceptionHandler> logger) : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            logger.LogError(exception, "news.unhandled");
            if (httpContext.Response.HasStarted)
            {
                return true;
            }

            if (exception is BadHttpRequestException badRequest)
            {
                await ProblemResults.Status(httpContext, badRequest.StatusCode, "news.request.malformed")
                    .ExecuteAsync(httpContext);
                return true;
            }

            await ProblemResults.Status(httpContext, StatusCodes.Status500InternalServerError, "news.unhandled")
                .ExecuteAsync(httpContext);
            return true;
        }
    }
}