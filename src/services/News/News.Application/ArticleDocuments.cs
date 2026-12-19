using System.Text.Json;

using News.Domain;

namespace News.Application
{
    public static class ArticleDocuments
    {
        public const string Created = "article.created";

        public const string Revised = "article.revised";

        public const string Published = "article.published";

        public const string Type = "article";

        private static readonly JsonSerializerOptions Options = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        };

        public static string Describe(Article article)
        {
            return JsonSerializer.Serialize(
                new ArticleAudit(
                    article.Title.Polish ?? "",
                    article.Title.English ?? "",
                    VisibilityText.Format(article.Visibility)),
                Options);
        }

        private sealed record ArticleAudit(string TitlePl, string TitleEn, string Visibility);
    }
}