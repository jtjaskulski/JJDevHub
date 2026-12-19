namespace Cv.Application.ReadModels
{
    public sealed record ManagedTextSection(Guid Id, string TextPl, string TextEn, int Version, bool Hidden);
}