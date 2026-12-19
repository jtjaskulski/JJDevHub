namespace Learning.Application.ReadModels
{
    public interface IReadQueries
    {
        Task<IReadOnlyList<CourseListItem>> ListCoursesAsync(
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken);

        Task<(CourseDetail Detail, int Version)?> FindCourseAsync(
            string slug,
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken,
            bool includeSource = false);

        Task<(LessonDetail Detail, int Version)?> FindLessonAsync(
            string slug,
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken,
            bool includeSource = false);

        Task<IReadOnlyList<LessonOutline>> ListLessonOutlinesAsync(
            string courseSlug,
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken);

        Task<TechnologyDetail?> FindTechnologyAsync(
            string slug,
            ContentLanguage language,
            CancellationToken cancellationToken);

        Task<IReadOnlyList<TechnologyDetail>> ListTechnologiesBySlugsAsync(
            IReadOnlyList<string> slugs,
            ContentLanguage language,
            CancellationToken cancellationToken);

        Task<IReadOnlyList<CourseByTechnology>> ListCoursesByTechnologiesAsync(
            IReadOnlyList<string> technologySlugs,
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken);
    }
}