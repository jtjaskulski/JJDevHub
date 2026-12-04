namespace Learning.Api.Endpoints
{
    public sealed class WritesEnabledFilter(LearningWriteGate gate) : IEndpointFilter
    {
        public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
        {
            if (!gate.Enabled)
            {
                return new ValueTask<object?>(Results.NotFound());
            }

            return next(context);
        }
    }
}