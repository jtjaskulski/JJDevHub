using Learning.Application.ReadModels;
using Learning.Domain;
using Learning.Infrastructure.Read;

namespace Learning.Api.Tests
{
    public sealed class MemoryReadQueries : IReadQueries
    {
        private readonly Dictionary<string, StoredLesson> _lessons = [];

        private readonly Dictionary<string, StoredTechnology> _technologies = [];

        private readonly List<StoredCourse> _courses = [];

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
            CancellationToken cancellationToken,
            bool includeSource = false)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string[] visibilities = VisibilityScopeValues.Of(scope);
            foreach (StoredCourse course in _courses)
            {
                if (course.Slug != slug || !Contains(visibilities, course.Visibility))
                {
                    continue;
                }

                var detail = new CourseDetail(
                    course.Slug,
                    course.TechnologySlug,
                    Text(course.TitlePl, course.TitleEn, language),
                    course.Visibility,
                    includeSource ? course.TitlePl : null,
                    includeSource ? course.TitleEn : null);
                return Task.FromResult<(CourseDetail Detail, int Version)?>((detail, 1));
            }

            return Task.FromResult<(CourseDetail Detail, int Version)?>(null);
        }

        public Task<(LessonDetail Detail, int Version)?> FindLessonAsync(
            string slug,
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken,
            bool includeSource = false)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!_lessons.TryGetValue(slug, out StoredLesson? lesson))
            {
                return Task.FromResult<(LessonDetail Detail, int Version)?>(null);
            }

            if (!VisibilityScopeValues.Of(scope).Contains(lesson.Visibility))
            {
                return Task.FromResult<(LessonDetail Detail, int Version)?>(null);
            }

            string title = Text(lesson.TitlePl, lesson.TitleEn, language);
            string html = LessonHtml.Render(Text(lesson.BodyPl, lesson.BodyEn, language));
            var detail = new LessonDetail(
                lesson.Slug,
                lesson.CourseSlug,
                title,
                html,
                lesson.Order,
                lesson.Visibility,
                null,
                includeSource ? lesson.TitlePl : null,
                includeSource ? lesson.TitleEn : null,
                includeSource ? lesson.BodyPl : null,
                includeSource ? lesson.BodyEn : null);
            return Task.FromResult<(LessonDetail Detail, int Version)?>((detail, lesson.Version));
        }

        public Task<IReadOnlyList<LessonOutline>> ListLessonOutlinesAsync(
            string courseSlug,
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string[] visibilities = VisibilityScopeValues.Of(scope);
            var items = new List<LessonOutline>();
            foreach (StoredLesson lesson in _lessons.Values)
            {
                if (lesson.CourseSlug != courseSlug || !Contains(visibilities, lesson.Visibility))
                {
                    continue;
                }

                items.Add(new LessonOutline(
                    lesson.Slug,
                    Text(lesson.TitlePl, lesson.TitleEn, language),
                    lesson.Order));
            }

            items.Sort(static (left, right) =>
            {
                int order = left.Order.CompareTo(right.Order);
                if (order != 0)
                {
                    return order;
                }

                return string.CompareOrdinal(left.Slug, right.Slug);
            });
            return Task.FromResult<IReadOnlyList<LessonOutline>>(items);
        }

        public void AddTechnology(string slug, string namePl, string nameEn)
        {
            _technologies[slug] = new StoredTechnology(slug, namePl, nameEn);
        }

        public void AddCourse(
            string slug,
            string technologySlug,
            string titlePl,
            string titleEn,
            string visibility,
            int lessonCount)
        {
            _courses.Add(new StoredCourse(slug, technologySlug, titlePl, titleEn, visibility, lessonCount));
        }

        public Task<TechnologyDetail?> FindTechnologyAsync(
            string slug,
            ContentLanguage language,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!_technologies.TryGetValue(slug, out StoredTechnology? technology))
            {
                return Task.FromResult<TechnologyDetail?>(null);
            }

            return Task.FromResult<TechnologyDetail?>(
                new TechnologyDetail(technology.Slug, Text(technology.NamePl, technology.NameEn, language)));
        }

        public Task<IReadOnlyList<TechnologyDetail>> ListTechnologiesBySlugsAsync(
            IReadOnlyList<string> slugs,
            ContentLanguage language,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var items = new List<TechnologyDetail>();
            foreach (string slug in slugs)
            {
                if (!_technologies.TryGetValue(slug, out StoredTechnology? technology))
                {
                    continue;
                }

                items.Add(new TechnologyDetail(technology.Slug, Text(technology.NamePl, technology.NameEn, language)));
            }

            return Task.FromResult<IReadOnlyList<TechnologyDetail>>(items);
        }

        public Task<IReadOnlyList<CourseByTechnology>> ListCoursesByTechnologiesAsync(
            IReadOnlyList<string> technologySlugs,
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string[] visibilities = VisibilityScopeValues.Of(scope);
            var items = new List<CourseByTechnology>();
            foreach (StoredCourse course in _courses)
            {
                if (!Contains(technologySlugs, course.TechnologySlug) || !Contains(visibilities, course.Visibility))
                {
                    continue;
                }

                items.Add(new CourseByTechnology(
                    course.Slug,
                    course.TechnologySlug,
                    Text(course.TitlePl, course.TitleEn, language),
                    course.Visibility,
                    course.LessonCount));
            }

            return Task.FromResult<IReadOnlyList<CourseByTechnology>>(items);
        }

        private static bool Contains(IReadOnlyList<string> values, string candidate)
        {
            foreach (string value in values)
            {
                if (value == candidate)
                {
                    return true;
                }
            }

            return false;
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

        private sealed record StoredTechnology(string Slug, string NamePl, string NameEn);

        private sealed record StoredCourse(
            string Slug,
            string TechnologySlug,
            string TitlePl,
            string TitleEn,
            string Visibility,
            int LessonCount);
    }
}