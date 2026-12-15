namespace Cv.Application.ReadModels
{
    public sealed record PublicCv(
        PublicProfile? Profile,
        IReadOnlyList<PublicTextSection> Positions,
        IReadOnlyList<PublicProject> Projects,
        IReadOnlyList<PublicTextSection> Educations,
        IReadOnlyList<PublicTextSection> Activities,
        IReadOnlyList<PublicTextSection> Languages,
        IReadOnlyList<PublicSkill> Skills);
}