namespace Cv.Infrastructure.Read
{
    public sealed record SectionDocument(
        string Kind,
        Guid Id,
        SectionBody Body,
        bool Hidden,
        bool Removed,
        int Version);
}