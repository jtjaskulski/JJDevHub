using System.Text.Json;

using JJDevHub.Shared.Kernel;

using Microsoft.Extensions.Hosting;

namespace Learning.Api.Endpoints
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
            return new ProblemResults(ProblemDetailsMapper.Create(error, Language(httpContext), Correlation(httpContext)));
        }

        public static ProblemResults Status(HttpContext httpContext, int status, string code)
        {
            return new ProblemResults(ProblemDetailsMapper.Create(status, code, Language(httpContext), Correlation(httpContext)));
        }

        public async Task ExecuteAsync(HttpContext httpContext)
        {
            if (!string.IsNullOrWhiteSpace(_document.CorrelationId))
            {
                httpContext.Response.Headers[Extensions.CorrelationHeader] = _document.CorrelationId;
            }

            httpContext.Response.StatusCode = _document.Status;
            httpContext.Response.ContentType = "application/problem+json";
            byte[] json = JsonSerializer.SerializeToUtf8Bytes(_document, Json);
            await httpContext.Response.Body.WriteAsync(json, httpContext.RequestAborted);
        }

        private static string Language(HttpContext httpContext)
        {
            return httpContext.Request.Headers.AcceptLanguage.ToString();
        }

        private static string Correlation(HttpContext httpContext)
        {
            if (httpContext.Items.TryGetValue(Extensions.CorrelationItem, out object? stored)
                && stored is string correlationId
                && !string.IsNullOrWhiteSpace(correlationId))
            {
                return correlationId;
            }

            string current = httpContext.Response.Headers[Extensions.CorrelationHeader].ToString();
            if (!string.IsNullOrWhiteSpace(current))
            {
                return current;
            }

            return httpContext.Request.Headers[Extensions.CorrelationHeader].ToString();
        }
    }
}