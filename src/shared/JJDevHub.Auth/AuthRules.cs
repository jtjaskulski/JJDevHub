namespace JJDevHub.Auth
{
    public static class AuthRules
    {
        public const string Owner = "owner";

        public const string Student = "student";

        public const string Audience = "jjdevhub";

        public const string Role = "role";

        public const string Subject = "sub";

        public static readonly TimeSpan ClockSkew = TimeSpan.FromMinutes(1);
    }
}