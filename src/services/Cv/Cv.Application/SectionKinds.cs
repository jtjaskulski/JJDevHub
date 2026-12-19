namespace Cv.Application
{
    public static class SectionKinds
    {
        public const string Profile = "profile";

        public const string Position = "position";

        public const string Project = "project";

        public const string Education = "education";

        public const string Activity = "activity";

        public const string Skill = "skill";

        public const string Language = "language";

        public static string Stream(string kind, Guid id)
        {
            return kind + "/" + id.ToString("D");
        }
    }
}