using Cv.Application;
using Cv.Application.Ports;

namespace Cv.Api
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