using News.Application;
using News.Application.Ports;

namespace News.Api
{
    public sealed class HttpCorrelationId(IHttpContextAccessor http) : ICorrelationId
    {
        public string Current
        {
            get
            {
                HttpContext? context = http.HttpContext;
                if (context is null)
                {
                    return FixedCorrelationId.Value;
                }

                if (context.Items.TryGetValue(Microsoft.Extensions.Hosting.Extensions.CorrelationItem, out object? stored)
                    && stored is string value
                    && !string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }

                return FixedCorrelationId.Value;
            }
        }
    }
}