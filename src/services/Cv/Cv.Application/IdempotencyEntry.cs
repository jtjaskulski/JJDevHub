namespace Cv.Application
{
    public sealed record IdempotencyEntry(
        int StatusCode,
        string Body,
        string? ContentType,
        string? Location,
        string? ETag,
        string RequestHash);
}