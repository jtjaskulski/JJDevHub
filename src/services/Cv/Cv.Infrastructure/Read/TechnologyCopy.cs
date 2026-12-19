namespace Cv.Infrastructure.Read
{
    public sealed record TechnologyCopy(
        string Slug,
        string NamePl,
        string NameEn,
        bool Deleted,
        int StateVersion);
}