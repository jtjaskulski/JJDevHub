using Learning.Application;
using Learning.Application.Ports;

namespace Learning.Api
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

                if (context.Items.TryGetValue(Extensions.CorrelationItem, out object? stored)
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