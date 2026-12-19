namespace Cv.Projector
{
    public sealed record SectionRead(Guid MessageId, string Key, string Type, string Payload, int StreamVersion);
}