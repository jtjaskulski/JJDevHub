using Learning.Application.ReadModels;

namespace Learning.Api.Tests
{
    public sealed class CountingReadQueries(IReadQueries inner, CourseReadCounter counter) : IReadQueries
    {
        public Task<IReadOnlyList<CourseListItem>> ListCoursesAsync(
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken)
        {
            return inner.ListCoursesAsync(scope, language, cancellationToken);
        }

        public Task<(CourseDetail Detail, int Version)?> FindCourseAsync(
            string slug,
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken,
            bool includeSource = false)
        {
            return inner.FindCourseAsync(slug, scope, language, cancellationToken, includeSource);
        }

        public Task<(LessonDetail Detail, int Version)?> FindLessonAsync(
            string slug,
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken,
            bool includeSource = false)
        {
            return inner.FindLessonAsync(slug, scope, language, cancellationToken, includeSource);
        }

        public Task<IReadOnlyList<LessonOutline>> ListLessonOutlinesAsync(
            string courseSlug,
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken)
        {
            return inner.ListLessonOutlinesAsync(courseSlug, scope, language, cancellationToken);
        }

        public Task<TechnologyDetail?> FindTechnologyAsync(
            string slug,
            ContentLanguage language,
            CancellationToken cancellationToken)
        {
            return inner.FindTechnologyAsync(slug, language, cancellationToken);
        }

        public Task<IReadOnlyList<TechnologyDetail>> ListTechnologiesBySlugsAsync(
            IReadOnlyList<string> slugs,
            ContentLanguage language,
            CancellationToken cancellationToken)
        {
            return inner.ListTechnologiesBySlugsAsync(slugs, language, cancellationToken);
        }

        public Task<IReadOnlyList<CourseByTechnology>> ListCoursesByTechnologiesAsync(
            IReadOnlyList<string> technologySlugs,
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken)
        {
            counter.Increment();
            return inner.ListCoursesByTechnologiesAsync(technologySlugs, scope, language, cancellationToken);
        }
    }
}