namespace Learning.Api.Endpoints
{
    public sealed class IdempotencyScope(string name)
    {
        public string Name { get; } = name;
    }
}