using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

using JJDevHub.Auth;
using JJDevHub.Content;
using JJDevHub.EventStore;
using JJDevHub.Testing;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using News.Application.ReadModels;

using Shouldly;

namespace News.Api.Tests
{
    public sealed class ArticleReadTests
    {
        [Fact]
        public async Task Get_article_does_not_load_stream()
        {
            await using NewsReadFactory factory = new();
            factory.Queries.Add(
                "notatka",
                "Tytul",
                "Title",
                "# Tresc\n\n<script>alert(1)</script>\n\n```\nvar x = 1;\n```",
                "# Body",
                "public",
                2);

            using HttpResponseMessage response = await factory.GetAsync("/articles/notatka", null, null);
            string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

            factory.Services.GetService<IEventStore>().ShouldBeNull();
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            response.Headers.ETag.ShouldNotBeNull();
            response.Headers.ETag.Tag.ShouldBe("\"v2\"");
            using JsonDocument document = JsonDocument.Parse(body);
            string html = document.RootElement.GetProperty("html").GetString() ?? "";
            html.Contains("<script", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
            (html.Contains("<pre", StringComparison.Ordinal) || html.Contains("<code", StringComparison.Ordinal)).ShouldBeTrue();
            document.RootElement.GetProperty("title").GetString().ShouldBe("Tytul");
            document.RootElement.TryGetProperty("bodyPl", out _).ShouldBeFalse();
            document.RootElement.TryGetProperty("bodyEn", out _).ShouldBeFalse();
            document.RootElement.TryGetProperty("markdown", out _).ShouldBeFalse();
        }

        [Fact]
        public async Task Private_article_is_not_found_for_guest()
        {
            await using NewsReadFactory factory = new();
            factory.Queries.Add("tajemnica", "Prywatna", "Private", "tresc", "body", "private", 1);

            using HttpResponseMessage response = await factory.GetAsync("/articles/tajemnica", null, null);
            string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            TypeOf(body).ShouldBe("news.article.not_found");
        }

        [Fact]
        public async Task Missing_article_uses_the_same_problem_type()
        {
            await using NewsReadFactory factory = new();

            using HttpResponseMessage response = await factory.GetAsync("/articles/brak", null, null);
            string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            TypeOf(body).ShouldBe("news.article.not_found");
        }

        [Fact]
        public async Task Student_sees_students_article_and_not_private()
        {
            await using NewsReadFactory factory = new();
            factory.Queries.Add("dla-studentow", "Studenci", "Students", "tresc", "body", "students", 1);
            factory.Queries.Add("tajemnica", "Prywatna", "Private", "tresc", "body", "private", 1);

            using HttpResponseMessage visible = await factory.GetAsync("/articles/dla-studentow", AuthRules.Student, null);
            using HttpResponseMessage hidden = await factory.GetAsync("/articles/tajemnica", AuthRules.Student, null);
            string hiddenBody = await hidden.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

            visible.StatusCode.ShouldBe(HttpStatusCode.OK);
            hidden.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            TypeOf(hiddenBody).ShouldBe("news.article.not_found");
        }

        [Fact]
        public async Task Owner_sees_private_article()
        {
            await using NewsReadFactory factory = new();
            factory.Queries.Add("tajemnica", "Prywatna", "Private", "tresc", "body", "private", 3);

            using HttpResponseMessage response = await factory.GetAsync("/articles/tajemnica", AuthRules.Owner, null);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            response.Headers.ETag.ShouldNotBeNull();
            response.Headers.ETag.Tag.ShouldBe("\"v3\"");
        }

        [Fact]
        public async Task Owner_sees_article_source()
        {
            await using NewsReadFactory factory = new();
            factory.Queries.Add("notatka", "Tytul", "Title", "# Tresc", "# Body", "public", 2);

            using HttpResponseMessage response = await factory.GetAsync("/articles/notatka", AuthRules.Owner, null);
            string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            using JsonDocument document = JsonDocument.Parse(body);
            document.RootElement.GetProperty("bodyPl").GetString().ShouldBe("# Tresc");
            document.RootElement.GetProperty("bodyEn").GetString().ShouldBe("# Body");
            document.RootElement.GetProperty("titlePl").GetString().ShouldBe("Tytul");
            document.RootElement.GetProperty("titleEn").GetString().ShouldBe("Title");
        }

        [Fact]
        public async Task Guest_does_not_see_students_article()
        {
            await using NewsReadFactory factory = new();
            factory.Queries.Add("dla-studentow", "Studenci", "Students", "tresc", "body", "students", 1);

            using HttpResponseMessage response = await factory.GetAsync("/articles/dla-studentow", null, null);
            string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            TypeOf(body).ShouldBe("news.article.not_found");
        }

        [Fact]
        public async Task List_returns_titles_without_html()
        {
            await using NewsReadFactory factory = new();
            factory.Queries.Add("b-notatka", "Beta", "Beta", "cala tresc b", "body b", "public", 1);
            factory.Queries.Add("a-notatka", "Alfa", "Alpha", "cala tresc a", "body a", "public", 1);
            factory.Queries.Add("tajemnica", "Prywatna", "Private", "sekret", "secret", "private", 1);

            using HttpResponseMessage response = await factory.GetAsync("/articles", null, null);
            string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            using JsonDocument document = JsonDocument.Parse(body);
            document.RootElement.GetArrayLength().ShouldBe(2);
            document.RootElement[0].GetProperty("slug").GetString().ShouldBe("a-notatka");
            document.RootElement[0].GetProperty("title").GetString().ShouldBe("Alfa");
            document.RootElement[0].GetProperty("visibility").GetString().ShouldBe("public");
            document.RootElement[1].GetProperty("slug").GetString().ShouldBe("b-notatka");
            document.RootElement[0].TryGetProperty("html", out _).ShouldBeFalse();
            document.RootElement[0].TryGetProperty("bodyPl", out _).ShouldBeFalse();
            document.RootElement[0].TryGetProperty("bodyEn", out _).ShouldBeFalse();
            body.Contains("cala tresc", StringComparison.Ordinal).ShouldBeFalse();
        }

        [Fact]
        public async Task English_accept_language_selects_english_title_and_html()
        {
            await using NewsReadFactory factory = new();
            factory.Queries.Add("notatka", "Polski", "English", "# Polski", "# English", "public", 1);

            using HttpResponseMessage response = await factory.GetAsync("/articles/notatka", null, "en");
            string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            using JsonDocument document = JsonDocument.Parse(body);
            document.RootElement.GetProperty("title").GetString().ShouldBe("English");
            string html = document.RootElement.GetProperty("html").GetString() ?? "";
            html.ShouldContain("English");
            html.Contains("Polski", StringComparison.Ordinal).ShouldBeFalse();
        }

        [Fact]
        public async Task Missing_accept_language_selects_polish()
        {
            await using NewsReadFactory factory = new();
            factory.Queries.Add("notatka", "Polski", "English", "# Polski", "# English", "public", 1);

            using HttpResponseMessage response = await factory.GetAsync("/articles/notatka", null, null);
            string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            using JsonDocument document = JsonDocument.Parse(body);
            document.RootElement.GetProperty("title").GetString().ShouldBe("Polski");
            string html = document.RootElement.GetProperty("html").GetString() ?? "";
            html.ShouldContain("Polski");
        }

        [Fact]
        public async Task Unpublished_public_article_is_visible()
        {
            await using NewsReadFactory factory = new();
            factory.Queries.Add("szkic", "Szkic", "Draft", "# Szkic", "# Draft", "public", 1);

            using HttpResponseMessage response = await factory.GetAsync("/articles/szkic", null, null);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        private static string TypeOf(string json)
        {
            using JsonDocument document = JsonDocument.Parse(json);
            return document.RootElement.GetProperty("type").GetString() ?? "";
        }
    }

    internal sealed class NewsReadFactory : WebApplicationFactory<Program>
    {
        public MemoryArticleQueries Queries { get; } = new();

        public async Task<HttpResponseMessage> GetAsync(string path, string? role, string? language)
        {
            HttpClient client = CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            if (role is not null)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", JwksStub.Shared.Issue(role, role));
            }

            if (language is not null)
            {
                request.Headers.TryAddWithoutValidation("Accept-Language", language);
            }

            return await client.SendAsync(request);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("News:Memory", "true");
            builder.UseSetting("ConnectionStrings:news-write", "");
            builder.UseSetting("ConnectionStrings:news-read", "");
            builder.UseSetting("Auth:Authority", JwksStub.Shared.Authority);
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<IReadQueries>(Queries);
            });
        }
    }

    internal sealed class MemoryArticleQueries : IReadQueries
    {
        private readonly List<StoredArticle> _articles = [];

        public void Add(
            string slug,
            string titlePl,
            string titleEn,
            string bodyPl,
            string bodyEn,
            string visibility,
            int version)
        {
            _articles.Add(new StoredArticle(slug, titlePl, titleEn, bodyPl, bodyEn, visibility, version));
        }

        public Task<IReadOnlyList<ArticleListItem>> ListArticlesAsync(
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var items = new List<ArticleListItem>();
            foreach (StoredArticle article in Ordered())
            {
                if (!Allowed(article, scope))
                {
                    continue;
                }

                items.Add(new ArticleListItem(article.Slug, Text(article.TitlePl, article.TitleEn, language), article.Visibility));
            }

            return Task.FromResult<IReadOnlyList<ArticleListItem>>(items);
        }

        public Task<(ArticleDetail Detail, int Version)?> FindArticleAsync(
            string slug,
            VisibilityScope scope,
            ContentLanguage language,
            CancellationToken cancellationToken,
            bool includeSource = false)
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (StoredArticle article in _articles)
            {
                if (article.Slug != slug || !Allowed(article, scope))
                {
                    continue;
                }

                string markdown = Text(article.BodyPl, article.BodyEn, language);
                var detail = new ArticleDetail(
                    article.Slug,
                    Text(article.TitlePl, article.TitleEn, language),
                    MarkdownHtml.Render(markdown),
                    article.Visibility,
                    includeSource ? article.TitlePl : null,
                    includeSource ? article.TitleEn : null,
                    includeSource ? article.BodyPl : null,
                    includeSource ? article.BodyEn : null);
                return Task.FromResult<(ArticleDetail Detail, int Version)?>((detail, article.Version));
            }

            return Task.FromResult<(ArticleDetail Detail, int Version)?>(null);
        }

        private IEnumerable<StoredArticle> Ordered()
        {
            return _articles.OrderBy(article => article.Slug, StringComparer.Ordinal);
        }

        private static bool Allowed(StoredArticle article, VisibilityScope scope)
        {
            return VisibilityScopeValues.Of(scope).Contains(article.Visibility);
        }

        private static string Text(string polish, string english, ContentLanguage language)
        {
            if (language == ContentLanguage.English)
            {
                return english;
            }

            return polish;
        }

        private sealed record StoredArticle(
            string Slug,
            string TitlePl,
            string TitleEn,
            string BodyPl,
            string BodyEn,
            string Visibility,
            int Version);
    }
}