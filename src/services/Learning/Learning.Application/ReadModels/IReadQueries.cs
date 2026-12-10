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
            CancellationToken cancellationToken);

        Task<(LessonDetail Detail, int Version)?> FindLessonAsync(
            string slug,
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken);
    }
}