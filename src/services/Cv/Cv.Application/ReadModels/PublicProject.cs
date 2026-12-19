namespace Cv.Application.ReadModels
{
    public sealed record PublicProject(
        Guid Id,
        string TextPl,
        string TextEn,
        IReadOnlyList<string> TechnologySlugs,
        int Version);
}