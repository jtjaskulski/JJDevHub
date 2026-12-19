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
            WHERE kind = 'course' AND visibility = ANY(@visibilities)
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
            WHERE kind = 'course' AND slug = @slug AND visibility = ANY(@visibilities);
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
            WHERE kind = 'lesson' AND slug = @slug AND visibility = ANY(@visibilities);
            """;

        private const string LessonOutlinesSql =
            """
            SELECT slug AS "Slug",
                   payload->>'titlePl' AS "TitlePl",
                   payload->>'titleEn' AS "TitleEn",
                   COALESCE((payload->>'order')::int, 0) AS "SortOrder"
            FROM catalog_document
            WHERE kind = 'lesson'
              AND payload->>'courseSlug' = @courseSlug
              AND visibility = ANY(@visibilities)
            ORDER BY "SortOrder", slug;
            """;

        private const string TechnologySql =
            """
            SELECT slug AS "Slug",
                   payload->>'namePl' AS "NamePl",
                   payload->>'nameEn' AS "NameEn"
            FROM catalog_document
            WHERE kind = 'technology' AND slug = @slug;
            """;

        private const string TechnologiesSql =
            """
            SELECT slug AS "Slug",
                   payload->>'namePl' AS "NamePl",
                   payload->>'nameEn' AS "NameEn"
            FROM catalog_document
            WHERE kind = 'technology' AND slug = ANY(@slugs)
            ORDER BY slug;
            """;

        private const string CoursesByTechnologySql =
            """
            SELECT c.slug AS "Slug",
                   COALESCE(c.payload->>'technologySlug', '') AS "TechnologySlug",
                   c.payload->>'titlePl' AS "TitlePl",
                   c.payload->>'titleEn' AS "TitleEn",
                   c.visibility AS "Visibility",
                   (
                       SELECT COUNT(*)::int
                       FROM catalog_document AS lesson
                       WHERE lesson.kind = 'lesson'
                         AND lesson.payload->>'courseSlug' = c.slug
                         AND lesson.visibility = ANY(@visibilities)
                   ) AS "LessonCount"
            FROM catalog_document AS c
            WHERE c.kind = 'course'
              AND c.visibility = ANY(@visibilities)
              AND c.payload->>'technologySlug' = ANY(@technologySlugs)
            ORDER BY c.slug;
            """;

        public async Task<IReadOnlyList<CourseListItem>> ListCoursesAsync(
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken)
        {
            string[] visibilities = VisibilityScopeValues.Of(scope);
            await using NpgsqlConnection connection = await dataSource.OpenConnectionAsync(cancellationToken);
            var definition = new CommandDefinition(ListCoursesSql, new { visibilities }, cancellationToken: cancellationToken);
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
            CancellationToken cancellationToken,
            bool includeSource = false)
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
                row.Visibility,
                includeSource ? row.TitlePl ?? "" : null,
                includeSource ? row.TitleEn ?? "" : null);
            return (detail, row.Version);
        }

        public async Task<(LessonDetail Detail, int Version)?> FindLessonAsync(
            string slug,
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken,
            bool includeSource = false)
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
                row.Level,
                includeSource ? row.TitlePl ?? "" : null,
                includeSource ? row.TitleEn ?? "" : null,
                includeSource ? row.BodyPl ?? "" : null,
                includeSource ? row.BodyEn ?? "" : null);
            return (detail, row.Version);
        }

        public async Task<IReadOnlyList<LessonOutline>> ListLessonOutlinesAsync(
            string courseSlug,
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken)
        {
            string[] visibilities = VisibilityScopeValues.Of(scope);
            await using NpgsqlConnection connection = await dataSource.OpenConnectionAsync(cancellationToken);
            var definition = new CommandDefinition(
                LessonOutlinesSql,
                new { courseSlug, visibilities },
                cancellationToken: cancellationToken);
            IEnumerable<LessonOutlineRow> rows = await connection.QueryAsync<LessonOutlineRow>(definition);
            var items = new List<LessonOutline>();
            foreach (LessonOutlineRow row in rows)
            {
                items.Add(new LessonOutline(row.Slug, Text(row.TitlePl, row.TitleEn, language), row.SortOrder));
            }

            return items;
        }

        public async Task<TechnologyDetail?> FindTechnologyAsync(
            string slug,
            ContentLanguage language,
            CancellationToken cancellationToken)
        {
            await using NpgsqlConnection connection = await dataSource.OpenConnectionAsync(cancellationToken);
            var definition = new CommandDefinition(TechnologySql, new { slug }, cancellationToken: cancellationToken);
            TechnologyRow? row = await connection.QuerySingleOrDefaultAsync<TechnologyRow>(definition);
            if (row is null)
            {
                return null;
            }

            return new TechnologyDetail(row.Slug, Text(row.NamePl, row.NameEn, language));
        }

        public async Task<IReadOnlyList<TechnologyDetail>> ListTechnologiesBySlugsAsync(
            IReadOnlyList<string> slugs,
            ContentLanguage language,
            CancellationToken cancellationToken)
        {
            if (slugs.Count == 0)
            {
                return [];
            }

            string[] keys = [.. slugs];
            await using NpgsqlConnection connection = await dataSource.OpenConnectionAsync(cancellationToken);
            var definition = new CommandDefinition(TechnologiesSql, new { slugs = keys }, cancellationToken: cancellationToken);
            IEnumerable<TechnologyRow> rows = await connection.QueryAsync<TechnologyRow>(definition);
            var items = new List<TechnologyDetail>();
            foreach (TechnologyRow row in rows)
            {
                items.Add(new TechnologyDetail(row.Slug, Text(row.NamePl, row.NameEn, language)));
            }

            return items;
        }

        public async Task<IReadOnlyList<CourseByTechnology>> ListCoursesByTechnologiesAsync(
            IReadOnlyList<string> technologySlugs,
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken)
        {
            if (technologySlugs.Count == 0)
            {
                return [];
            }

            string[] visibilities = VisibilityScopeValues.Of(scope);
            string[] keys = [.. technologySlugs];
            await using NpgsqlConnection connection = await dataSource.OpenConnectionAsync(cancellationToken);
            var definition = new CommandDefinition(
                CoursesByTechnologySql,
                new { visibilities, technologySlugs = keys },
                cancellationToken: cancellationToken);
            IEnumerable<CourseByTechnologyRow> rows = await connection.QueryAsync<CourseByTechnologyRow>(definition);
            var items = new List<CourseByTechnology>();
            foreach (CourseByTechnologyRow row in rows)
            {
                items.Add(new CourseByTechnology(
                    row.Slug,
                    row.TechnologySlug,
                    Text(row.TitlePl, row.TitleEn, language),
                    row.Visibility,
                    row.LessonCount));
            }

            return items;
        }

        private async Task<T?> FindAsync<T>(
            string sql,
            string slug,
            VisibilityScope scope,
            CancellationToken cancellationToken)
            where T : class
        {
            string[] visibilities = VisibilityScopeValues.Of(scope);
            await using NpgsqlConnection connection = await dataSource.OpenConnectionAsync(cancellationToken);
            var definition = new CommandDefinition(sql, new { slug, visibilities }, cancellationToken: cancellationToken);
            return await connection.QuerySingleOrDefaultAsync<T>(definition);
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

        private sealed record TechnologyRow(string Slug, string? NamePl, string? NameEn);

        private sealed record CourseByTechnologyRow(
            string Slug,
            string TechnologySlug,
            string? TitlePl,
            string? TitleEn,
            string Visibility,
            int LessonCount);

        private sealed record CourseDetailRow(
            string Slug,
            string? TechnologySlug,
            string? TitlePl,
            string? TitleEn,
            string Visibility,
            int Version);

        private sealed record LessonOutlineRow(string Slug, string? TitlePl, string? TitleEn, int SortOrder);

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