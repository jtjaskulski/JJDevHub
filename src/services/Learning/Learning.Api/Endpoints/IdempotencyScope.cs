namespace Learning.Api.Endpoints
{
    public sealed class IdempotencyScope(string name, string? routeValue = null)
    {
        public string Name { get; } = name;

        public string? RouteValue { get; } = routeValue;
    }
}