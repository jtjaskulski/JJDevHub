namespace Learning.Application.UseCases.Queries
{
    public sealed record AssistantAnswer(string Answer, IReadOnlyList<string> ToolsUsed);
}
