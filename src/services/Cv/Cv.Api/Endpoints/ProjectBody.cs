namespace Cv.Api.Endpoints
{
    public sealed record ProjectBody(string? TextPl, string? TextEn, string[]? TechnologySlugs, bool Hidden = false) : IIdempotentRequest;
}