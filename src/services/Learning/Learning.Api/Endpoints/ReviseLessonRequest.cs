namespace Learning.Api.Endpoints
{
    public sealed record ReviseLessonRequest(
        string TitlePl,
        string TitleEn,
        string BodyPl,
        string BodyEn,
        string Visibility,
        int Order);
}