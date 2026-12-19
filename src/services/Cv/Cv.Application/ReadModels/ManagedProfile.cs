namespace Cv.Application.ReadModels
{
    public sealed record ManagedProfile(Guid Id, string HeadlinePl, string HeadlineEn, int Version, bool Hidden);
}