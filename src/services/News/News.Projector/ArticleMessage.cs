namespace News.Projector
{
    public sealed record ArticleMessage(
        Guid MessageId,
        string Key,
        string Type,
        string Payload,
        int StreamVersion);
}