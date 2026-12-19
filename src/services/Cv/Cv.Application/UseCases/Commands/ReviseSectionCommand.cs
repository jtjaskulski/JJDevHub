namespace Cv.Application.UseCases.Commands
{
    public sealed record ReviseSectionCommand(
        string Kind,
        Guid Id,
        int ExpectedVersion,
        string? HeadlinePl,
        string? HeadlineEn,
        string? TextPl,
        string? TextEn,
        IReadOnlyList<string>? TechnologySlugs,
        string? TechnologySlug,
        string? Level,
        bool Hidden = false);
}