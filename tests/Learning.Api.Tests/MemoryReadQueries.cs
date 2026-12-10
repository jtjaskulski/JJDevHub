using Learning.Application.ReadModels;
using Learning.Domain;
using Learning.Infrastructure.Read;

namespace Learning.Api.Tests
{
    public sealed class MemoryReadQueries : IReadQueries
    {
        private readonly Dictionary<string, StoredLesson> _lessons = [];

        public void Add(Lesson lesson)
        {
            _lessons[lesson.Slug.Value] = new StoredLesson(
                lesson.Slug.Value,
                lesson.CourseSlug.Value,
                lesson.Name.Polish ?? "",
                lesson.Name.English ?? "",
                lesson.Body.Polish ?? "",
                lesson.Body.English ?? "",
                lesson.Order,
                VisibilityParser.Format(lesson.Visibility),
                lesson.Version);
        }

        public Task<IReadOnlyList<CourseListItem>> ListCoursesAsync(
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<IReadOnlyList<CourseListItem>>([]);
        }

        public Task<(CourseDetail Detail, int Version)?> FindCourseAsync(
            string slug,
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<(CourseDetail Detail, int Version)?>(null);
        }

        public Task<(LessonDetail Detail, int Version)?> FindLessonAsync(
            string slug,
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (scope != VisibilityScope.Public || !_lessons.TryGetValue(slug, out StoredLesson? lesson))
            {
                return Task.FromResult<(LessonDetail Detail, int Version)?>(null);
            }

            if (lesson.Visibility != "public")
            {
                return Task.FromResult<(LessonDetail Detail, int Version)?>(null);
            }

            string title = Text(lesson.TitlePl, lesson.TitleEn, language);
            string html = LessonHtml.Render(Text(lesson.BodyPl, lesson.BodyEn, language));
            var detail = new LessonDetail(lesson.Slug, lesson.CourseSlug, title, html, lesson.Order, lesson.Visibility, null);
            return Task.FromResult<(LessonDetail Detail, int Version)?>((detail, lesson.Version));
        }

        private static string Text(string polish, string english, ContentLanguage language)
        {
            if (language == ContentLanguage.English)
            {
                return english;
            }

            return polish;
        }

        private sealed record StoredLesson(
            string Slug,
            string CourseSlug,
            string TitlePl,
            string TitleEn,
            string BodyPl,
            string BodyEn,
            int Order,
            string Visibility,
            int Version);
    }
}