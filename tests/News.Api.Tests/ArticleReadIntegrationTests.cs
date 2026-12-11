using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using JJDevHub.Auth;
using JJDevHub.EventStore;
using JJDevHub.Testing;

using Microsoft.Extensions.DependencyInjection;

using Shouldly;

namespace News.Api.Tests
{
    public sealed class ArticleReadIntegrationTests(NewsReadPostgres postgres) : IClassFixture<NewsReadPostgres>
    {
        [Fact]
        [Trait("Category", "Integration")]
        public async Task Public_document_returns_sanitized_html_without_event_store()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await postgres.ClearAsync(cancellationToken);
            await postgres.InsertAsync(
                "skrypt",
                "Tytul",
                "Title",
                "# Tresc\n\n<script>alert(1)</script>",
                "# Body",
                "public",
                4,
                false,
                cancellationToken);
            using HttpClient client = postgres.CreateReadClient();

            using HttpResponseMessage response = await client.GetAsync("/articles/skrypt", cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            postgres.ReadServices.GetService<IEventStore>().ShouldBeNull();
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            response.Headers.ETag.ShouldNotBeNull();
            response.Headers.ETag.Tag.ShouldBe("\"v4\"");
            using JsonDocument document = JsonDocument.Parse(body);
            string html = document.RootElement.GetProperty("html").GetString() ?? "";
            html.ShouldContain("<h1");
            html.Contains("<script", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
            document.RootElement.TryGetProperty("bodyPl", out _).ShouldBeFalse();
            document.RootElement.TryGetProperty("markdown", out _).ShouldBeFalse();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Guest_hidden_and_missing_articles_share_not_found()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await postgres.ClearAsync(cancellationToken);
            await postgres.InsertAsync("prywatna", "Prywatna", "Private", "tresc", "body", "private", 1, false, cancellationToken);
            await postgres.InsertAsync("studenci", "Studenci", "Students", "tresc", "body", "students", 1, false, cancellationToken);
            using HttpClient client = postgres.CreateReadClient();

            using HttpResponseMessage missing = await client.GetAsync("/articles/brak", cancellationToken);
            using HttpResponseMessage hidden = await client.GetAsync("/articles/prywatna", cancellationToken);
            using HttpResponseMessage students = await client.GetAsync("/articles/studenci", cancellationToken);
            string missingBody = await missing.Content.ReadAsStringAsync(cancellationToken);
            string hiddenBody = await hidden.Content.ReadAsStringAsync(cancellationToken);
            string studentsBody = await students.Content.ReadAsStringAsync(cancellationToken);

            missing.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            hidden.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            students.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            TypeOf(missingBody).ShouldBe("news.article.not_found");
            TypeOf(hiddenBody).ShouldBe("news.article.not_found");
            TypeOf(studentsBody).ShouldBe("news.article.not_found");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Guest_list_omits_hidden_articles_and_html()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await postgres.ClearAsync(cancellationToken);
            await postgres.InsertAsync("b-notatka", "Beta", "Beta", "cala tresc", "body", "public", 1, false, cancellationToken);
            await postgres.InsertAsync("a-notatka", "Alfa", "Alpha", "cala tresc", "body", "public", 1, false, cancellationToken);
            await postgres.InsertAsync("prywatna", "Prywatna", "Private", "sekret", "secret", "private", 1, false, cancellationToken);
            using HttpClient client = postgres.CreateReadClient();

            using HttpResponseMessage response = await client.GetAsync("/articles", cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            using JsonDocument document = JsonDocument.Parse(body);
            document.RootElement.GetArrayLength().ShouldBe(2);
            document.RootElement[0].GetProperty("slug").GetString().ShouldBe("a-notatka");
            document.RootElement[0].GetProperty("title").GetString().ShouldBe("Alfa");
            document.RootElement[0].TryGetProperty("html", out _).ShouldBeFalse();
            document.RootElement[1].GetProperty("slug").GetString().ShouldBe("b-notatka");
            body.Contains("cala tresc", StringComparison.Ordinal).ShouldBeFalse();
            body.Contains("sekret", StringComparison.Ordinal).ShouldBeFalse();
            body.Contains("prywatna", StringComparison.Ordinal).ShouldBeFalse();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Get_right_after_post_may_be_not_found()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await postgres.ClearAsync(cancellationToken);
            const string slug = "okno-notatka";
            using HttpClient client = postgres.CreateWriteClient();
            using var request = new HttpRequestMessage(HttpMethod.Post, "/articles");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", JwksStub.Shared.Issue(AuthRules.Owner, "owner"));
            request.Headers.TryAddWithoutValidation("Idempotency-Key", "okno-1");
            request.Content = JsonContent.Create(new
            {
                slug,
                titlePl = "Tytul",
                titleEn = "Title",
                bodyPl = "# Tresc",
                bodyEn = "# Body",
                visibility = "public",
            });

            using HttpResponseMessage created = await client.SendAsync(request, cancellationToken);
            using HttpResponseMessage read = await client.GetAsync("/articles/" + slug, cancellationToken);
            string problem = await read.Content.ReadAsStringAsync(cancellationToken);

            created.StatusCode.ShouldBe(HttpStatusCode.Created);
            read.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            TypeOf(problem).ShouldBe("news.article.not_found");
            long documents = await postgres.CountDocumentsAsync(slug, cancellationToken);
            long streams = await postgres.CountStreamsAsync(slug, cancellationToken);
            documents.ShouldBe(0);
            streams.ShouldBe(1);
        }

        private static string TypeOf(string json)
        {
            using JsonDocument document = JsonDocument.Parse(json);
            return document.RootElement.GetProperty("type").GetString() ?? "";
        }
    }
}