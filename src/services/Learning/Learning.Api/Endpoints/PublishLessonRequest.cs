namespace Learning.Api.Endpoints
{
    public sealed record PublishLessonRequest(
        string Slug,
        string TitlePl,
        string TitleEn,
        string BodyPl,
        string BodyEn,
        string Visibility,
        int Order,
        string? Level = null) : IIdempotentRequest;
}