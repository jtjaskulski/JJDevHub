namespace Cv.Api.Endpoints
{
    public sealed record TextBody(string? TextPl, string? TextEn, bool Hidden = false) : IIdempotentRequest;
}