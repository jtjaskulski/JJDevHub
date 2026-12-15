namespace Cv.Infrastructure.Read
{
    public sealed record SectionBody(
        string? HeadlinePl,
        string? HeadlineEn,
        string? TextPl,
        string? TextEn,
        string[]? TechnologySlugs,
        string? TechnologySlug,
        string? Level);
}