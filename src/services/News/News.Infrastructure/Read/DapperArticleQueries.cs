using Dapper;

using JJDevHub.Content;

using News.Application.ReadModels;

using Npgsql;

namespace News.Infrastructure.Read
{
    public sealed class DapperArticleQueries(NpgsqlDataSource dataSource) : IReadQueries
    {
        private const string ListSql =
            """
            SELECT slug AS "Slug",
                   payload->>'titlePl' AS "TitlePl",
                   payload->>'titleEn' AS "TitleEn",
                   visibility AS "Visibility"
            FROM article_document
            WHERE visibility = ANY(@visibilities)
            ORDER BY slug;
            """;

        private const string DetailSql =
            """
            SELECT slug AS "Slug",
                   payload->>'titlePl' AS "TitlePl",
                   payload->>'titleEn' AS "TitleEn",
                   payload->>'bodyPl' AS "BodyPl",
                   payload->>'bodyEn' AS "BodyEn",
                   visibility AS "Visibility",
                   version AS "Version"
            FROM article_document
            WHERE slug = @slug AND visibility = ANY(@visibilities);
            """;

        public async Task<IReadOnlyList<ArticleListItem>> ListArticlesAsync(
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken)
        {
            string[] visibilities = VisibilityScopeValues.Of(scope);
            await using NpgsqlConnection connection = await dataSource.OpenConnectionAsync(cancellationToken);
            var definition = new CommandDefinition(ListSql, new { visibilities }, cancellationToken: cancellationToken);
            IEnumerable<ListRow> rows = await connection.QueryAsync<ListRow>(definition);
            var items = new List<ArticleListItem>();
            foreach (ListRow row in rows)
            {
                items.Add(new ArticleListItem(row.Slug, Text(row.TitlePl, row.TitleEn, language), row.Visibility));
            }

            return items;
        }

        public async Task<(ArticleDetail Detail, int Version)?> FindArticleAsync(
            string slug,
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken,
            bool includeSource = false)
        {
            string[] visibilities = VisibilityScopeValues.Of(scope);
            await using NpgsqlConnection connection = await dataSource.OpenConnectionAsync(cancellationToken);
            var definition = new CommandDefinition(DetailSql, new { slug, visibilities }, cancellationToken: cancellationToken);
            DetailRow? row = await connection.QuerySingleOrDefaultAsync<DetailRow>(definition);
            if (row is null)
            {
                return null;
            }

            string markdown = Text(row.BodyPl, row.BodyEn, language);
            var detail = new ArticleDetail(
                row.Slug,
                Text(row.TitlePl, row.TitleEn, language),
                MarkdownHtml.Render(markdown),
                row.Visibility,
                includeSource ? row.TitlePl ?? "" : null,
                includeSource ? row.TitleEn ?? "" : null,
                includeSource ? row.BodyPl ?? "" : null,
                includeSource ? row.BodyEn ?? "" : null);
            return (detail, row.Version);
        }

        private static string Text(string? polish, string? english, ContentLanguage language)
        {
            if (language == ContentLanguage.English)
            {
                return english ?? "";
            }

            return polish ?? "";
        }

        private sealed record ListRow(string Slug, string? TitlePl, string? TitleEn, string Visibility);

        private sealed record DetailRow(
            string Slug,
            string? TitlePl,
            string? TitleEn,
            string? BodyPl,
            string? BodyEn,
            string Visibility,
            int Version);
    }
}