namespace Learning.Application
{
    public sealed record IdempotencyEntry(
        int StatusCode,
        string Body,
        string? ContentType,
        string? Location,
        string RequestHash);
}