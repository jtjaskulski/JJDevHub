namespace Cv.Api.Endpoints
{
    public sealed record SkillBody(string? TechnologySlug, string? Level, bool Hidden = false) : IIdempotentRequest;
}