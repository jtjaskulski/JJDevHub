namespace Cv.Application.UseCases.Commands
{
    public sealed record CreateSectionCommand(
        string Kind,
        string? HeadlinePl,
        string? HeadlineEn,
        string? TextPl,
        string? TextEn,
        IReadOnlyList<string>? TechnologySlugs,
        string? TechnologySlug,
        string? Level,
        bool Hidden = false);
}