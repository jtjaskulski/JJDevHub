using System.Text.Json;

namespace JJDevHub.Audit
{
    public static class AuditDocuments
    {
        public const string AccountCreatedAction = "account.created";

        public const string LessonRevisedAction = "lesson.revised";

        public const string AccountType = "account";

        public const string LessonType = "lesson";

        private static readonly JsonSerializerOptions Options = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        };

        public static string AccountCreated(string email, string role)
        {
            return JsonSerializer.Serialize(new AccountCreatedDocument(email, role), Options);
        }

        public static string Lesson(
            string slug,
            string titlePl,
            string titleEn,
            string bodyPl,
            string bodyEn,
            string visibility,
            int order)
        {
            return JsonSerializer.Serialize(
                new LessonDocument(bodyEn, bodyPl, order, slug, titleEn, titlePl, visibility),
                Options);
        }

        private sealed record AccountCreatedDocument(string Email, string Role);

        private sealed record LessonDocument(
            string BodyEn,
            string BodyPl,
            int Order,
            string Slug,
            string TitleEn,
            string TitlePl,
            string Visibility);
    }
}