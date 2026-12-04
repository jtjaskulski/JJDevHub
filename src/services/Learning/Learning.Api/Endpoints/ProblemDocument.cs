namespace Learning.Api.Endpoints
{
    public sealed record ProblemDocument(string Type, string Title, int Status, string CorrelationId);
}