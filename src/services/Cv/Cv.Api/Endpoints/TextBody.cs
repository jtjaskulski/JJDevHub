namespace Cv.Api.Endpoints
{
    public sealed record TextBody(string? TextPl, string? TextEn) : IIdempotentRequest;
}