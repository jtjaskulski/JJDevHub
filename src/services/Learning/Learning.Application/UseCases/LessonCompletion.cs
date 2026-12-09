namespace Learning.Application.UseCases
{
    public sealed record LessonCompletion(DateTimeOffset CompletedAt, bool Created);
}