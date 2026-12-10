using Dapper;

using Learning.Application.ReadModels;

using Npgsql;

namespace Learning.Infrastructure.Read
{
    public sealed class DapperReadQueries(NpgsqlDataSource dataSource) : IReadQueries
    {
        private const string ListCoursesSql =
            """
            SELECT slug AS "Slug",
                   payload->>'titlePl' AS "TitlePl",
                   payload->>'titleEn' AS "TitleEn",
                   visibility AS "Visibility"
            FROM catalog_document
            WHERE kind = 'course' AND visibility = @visibility
            ORDER BY slug;
            """;

        private const string CourseSql =
            """
            SELECT slug AS "Slug",
                   payload->>'technologySlug' AS "TechnologySlug",
                   payload->>'titlePl' AS "TitlePl",
                   payload->>'titleEn' AS "TitleEn",
                   visibility AS "Visibility",
                   version AS "Version"
            FROM catalog_document
            WHERE kind = 'course' AND slug = @slug AND visibility = @visibility;
            """;

        private const string LessonSql =
            """
            SELECT slug AS "Slug",
                   payload->>'courseSlug' AS "CourseSlug",
                   payload->>'titlePl' AS "TitlePl",
                   payload->>'titleEn' AS "TitleEn",
                   payload->>'bodyPl' AS "BodyPl",
                   payload->>'bodyEn' AS "BodyEn",
                   COALESCE((payload->>'order')::int, 0) AS "SortOrder",
                   visibility AS "Visibility",
                   version AS "Version",
                   payload->>'level' AS "Level"
            FROM catalog_document
            WHERE kind = 'lesson' AND slug = @slug AND visibility = @visibility;
            """;

        public async Task<IReadOnlyList<CourseListItem>> ListCoursesAsync(
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken)
        {
            string visibility = VisibilityOf(scope);
            await using NpgsqlConnection connection = await dataSource.OpenConnectionAsync(cancellationToken);
            var definition = new CommandDefinition(ListCoursesSql, new { visibility }, cancellationToken: cancellationToken);
            IEnumerable<CourseRow> rows = await connection.QueryAsync<CourseRow>(definition);
            var items = new List<CourseListItem>();
            foreach (CourseRow row in rows)
            {
                items.Add(new CourseListItem(row.Slug, Text(row.TitlePl, row.TitleEn, language), row.Visibility));
            }

            return items;
        }

        public async Task<(CourseDetail Detail, int Version)?> FindCourseAsync(
            string slug,
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken)
        {
            CourseDetailRow? row = await FindAsync<CourseDetailRow>(CourseSql, slug, scope, cancellationToken);
            if (row is null)
            {
                return null;
            }

            var detail = new CourseDetail(
                row.Slug,
                row.TechnologySlug,
                Text(row.TitlePl, row.TitleEn, language),
                row.Visibility);
            return (detail, row.Version);
        }

        public async Task<(LessonDetail Detail, int Version)?> FindLessonAsync(
            string slug,
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken)
        {
            LessonRow? row = await FindAsync<LessonRow>(LessonSql, slug, scope, cancellationToken);
            if (row is null)
            {
                return null;
            }

            string markdown = Text(row.BodyPl, row.BodyEn, language);
            var detail = new LessonDetail(
                row.Slug,
                row.CourseSlug,
                Text(row.TitlePl, row.TitleEn, language),
                LessonHtml.Render(markdown),
                row.SortOrder,
                row.Visibility,
                row.Level);
            return (detail, row.Version);
        }

        private async Task<T?> FindAsync<T>(
            string sql,
            string slug,
            VisibilityScope scope,
            CancellationToken cancellationToken)
            where T : class
        {
            string visibility = VisibilityOf(scope);
            await using NpgsqlConnection connection = await dataSource.OpenConnectionAsync(cancellationToken);
            var definition = new CommandDefinition(sql, new { slug, visibility }, cancellationToken: cancellationToken);
            return await connection.QuerySingleOrDefaultAsync<T>(definition);
        }

        private static string VisibilityOf(VisibilityScope scope)
        {
            switch (scope)
            {
                case VisibilityScope.Public:
                    return "public";
                default:
                    throw new InvalidOperationException("learning.visibility.unknown");
            }
        }

        private static string Text(string? polish, string? english, ContentLanguage language)
        {
            if (language == ContentLanguage.English)
            {
                return english ?? "";
            }

            return polish ?? "";
        }

        private sealed record CourseRow(string Slug, string? TitlePl, string? TitleEn, string Visibility);

        private sealed record CourseDetailRow(
            string Slug,
            string? TechnologySlug,
            string? TitlePl,
            string? TitleEn,
            string Visibility,
            int Version);

        private sealed record LessonRow(
            string Slug,
            string? CourseSlug,
            string? TitlePl,
            string? TitleEn,
            string? BodyPl,
            string? BodyEn,
            int SortOrder,
            string Visibility,
            int Version,
            string? Level);
    }
}