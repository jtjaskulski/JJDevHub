using System.Text.Json;

using JJDevHub.Shared.Kernel;

namespace News.Api.Endpoints
{
    public sealed class ProblemResults : IResult
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        private readonly ProblemDocument _document;

        private ProblemResults(ProblemDocument document)
        {
            _document = document;
        }

        public static ProblemResults From(HttpContext httpContext, ResultError error)
        {
            return new ProblemResults(ProblemDetailsMapper.Create(error, Correlation(httpContext)));
        }

        public static ProblemResults Status(HttpContext httpContext, int status, string code)
        {
            return new ProblemResults(ProblemDetailsMapper.Create(status, code, Correlation(httpContext)));
        }

        public async Task ExecuteAsync(HttpContext httpContext)
        {
            if (!string.IsNullOrWhiteSpace(_document.CorrelationId))
            {
                httpContext.Response.Headers[Microsoft.Extensions.Hosting.Extensions.CorrelationHeader] = _document.CorrelationId;
            }

            httpContext.Response.StatusCode = _document.Status;
            httpContext.Response.ContentType = "application/problem+json";
            byte[] json = JsonSerializer.SerializeToUtf8Bytes(_document, Json);
            await httpContext.Response.Body.WriteAsync(json, httpContext.RequestAborted);
        }

        private static string Correlation(HttpContext httpContext)
        {
            if (httpContext.Items.TryGetValue(Microsoft.Extensions.Hosting.Extensions.CorrelationItem, out object? stored)
                && stored is string correlationId
                && !string.IsNullOrWhiteSpace(correlationId))
            {
                return correlationId;
            }

            return httpContext.Request.Headers[Microsoft.Extensions.Hosting.Extensions.CorrelationHeader].ToString();
        }
    }
}