namespace Cv.Api.Endpoints
{
    public sealed record SkillBody(string? TechnologySlug, string? Level) : IIdempotentRequest;
}