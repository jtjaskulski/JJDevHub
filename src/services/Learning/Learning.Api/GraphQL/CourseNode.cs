namespace Learning.Api.GraphQL
{
    public sealed class CourseNode
    {
        public CourseNode(string slug, string title, string visibility, int lessonCount, string technologySlug)
        {
            Slug = slug;
            Title = title;
            Visibility = visibility;
            LessonCount = lessonCount;
            TechnologySlug = technologySlug;
        }

        public string Slug { get; }

        public string Title { get; }

        public string Visibility { get; }

        public int LessonCount { get; }

        internal string TechnologySlug { get; }
    }
}