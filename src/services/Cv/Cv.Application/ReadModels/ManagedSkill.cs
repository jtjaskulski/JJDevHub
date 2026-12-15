namespace Cv.Application.ReadModels
{
    public sealed record ManagedSkill(
        Guid Id,
        string TechnologySlug,
        string Level,
        string NamePl,
        string NameEn,
        bool CatalogMissing,
        int Version,
        bool Hidden);
}