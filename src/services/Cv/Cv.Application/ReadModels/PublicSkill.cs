namespace Cv.Application.ReadModels
{
    public sealed record PublicSkill(
        Guid Id,
        string TechnologySlug,
        string Level,
        string NamePl,
        string NameEn,
        bool CatalogMissing,
        int Version);
}