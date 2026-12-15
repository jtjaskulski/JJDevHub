namespace Cv.Application.ReadModels
{
    public sealed record ManagedProject(
        Guid Id,
        string TextPl,
        string TextEn,
        IReadOnlyList<string> TechnologySlugs,
        int Version,
        bool Hidden);
}