namespace Cv.Application.ReadModels
{
    public sealed record ManagedCv(
        ManagedProfile? Profile,
        IReadOnlyList<ManagedTextSection> Positions,
        IReadOnlyList<ManagedProject> Projects,
        IReadOnlyList<ManagedTextSection> Educations,
        IReadOnlyList<ManagedTextSection> Activities,
        IReadOnlyList<ManagedTextSection> Languages,
        IReadOnlyList<ManagedSkill> Skills);
}