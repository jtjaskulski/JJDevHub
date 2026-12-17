using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using Shouldly;

namespace JJDevHub.Integration.Tests
{
    [Collection(nameof(IntegrationCollection))]
    public sealed class LessonPublishPathTests(LessonPublishStack stack) : IClassFixture<LessonPublishStack>
    {
        private const string Script = "<script>alert(1)</script>";

        private const string Paragraph = "Bezpieczny akapit";

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Published_lesson_is_readable_through_projection()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            string slug = Slug();
            string title = "Lekcja " + slug;
            PublishedCourse course = await PublishCourseAsync(cancellationToken);
            await PublishLessonAsync(course.Slug, slug, title, Script, "public", 1, null, cancellationToken);

            string body = await WaitForLessonAsync(
                stack.Anonymous,
                slug,
                text => TitleOf(text) == title,
                cancellationToken);

            TitleOf(body).ShouldBe(title);
            Text(body, "courseSlug").ShouldBe(course.Slug);
            Text(body, "visibility").ShouldBe("public");
            NumberOf(body, "order").ShouldBe(1);
            body.Contains("<script", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Revised_lesson_drops_script_from_projected_html()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            string slug = Slug();
            string title = "Lekcja " + slug;
            PublishedCourse course = await PublishCourseAsync(cancellationToken);
            await PublishLessonAsync(course.Slug, slug, title, "start", "public", 1, null, cancellationToken);
            LessonRead published = await WaitForReadAsync(
                stack.Anonymous,
                "/lessons/" + slug,
                text => TitleOf(text) == title,
                cancellationToken);
            await ReviseAsync(
                slug,
                published.Etag,
                title,
                Paragraph + "\n\n" + Script,
                "public",
                1,
                cancellationToken);
            string body = await WaitForLessonAsync(
                stack.Anonymous,
                slug,
                text => text.Contains(Paragraph, StringComparison.Ordinal),
                cancellationToken);

            TitleOf(body).ShouldBe(title);
            HtmlOf(body).Contains(Paragraph, StringComparison.Ordinal).ShouldBeTrue();
            body.Contains("<script", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Distinct_slugs_keep_their_own_titles()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            PublishedCourse course = await PublishCourseAsync(cancellationToken);
            string first = Slug();
            string second = Slug();
            string firstTitle = "Alfa " + first;
            string secondTitle = "Beta " + second;
            await PublishLessonAsync(course.Slug, first, firstTitle, "tresc", "public", 1, null, cancellationToken);
            await PublishLessonAsync(course.Slug, second, secondTitle, "tresc", "public", 2, null, cancellationToken);

            string firstBody = await WaitForLessonAsync(
                stack.Anonymous,
                first,
                text => TitleOf(text) == firstTitle,
                cancellationToken);
            string secondBody = await WaitForLessonAsync(
                stack.Anonymous,
                second,
                text => TitleOf(text) == secondTitle,
                cancellationToken);

            TitleOf(firstBody).ShouldBe(firstTitle);
            TitleOf(secondBody).ShouldBe(secondTitle);
            NumberOf(firstBody, "order").ShouldBe(1);
            NumberOf(secondBody, "order").ShouldBe(2);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Private_lesson_is_hidden_from_anonymous_read()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            string slug = Slug();
            string title = "Prywatna " + slug;
            PublishedCourse course = await PublishCourseAsync(cancellationToken);
            await PublishLessonAsync(course.Slug, slug, title, "tresc", "private", 1, null, cancellationToken);
            await WaitForLessonAsync(stack.Owner, slug, text => TitleOf(text) == title, cancellationToken);

            using HttpResponseMessage hidden = await stack.Anonymous.GetAsync("/lessons/" + slug, cancellationToken);

            hidden.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Repeated_idempotency_key_does_not_create_a_second_lesson()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            string slug = Slug();
            string title = "Lekcja " + slug;
            string key = Guid.NewGuid().ToString("N");
            PublishedCourse course = await PublishCourseAsync(cancellationToken);
            await PublishLessonAsync(course.Slug, slug, title, "tresc", "public", 1, key, cancellationToken);
            using HttpResponseMessage second = await PostLessonAsync(
                course.Slug,
                slug,
                title,
                "tresc",
                "public",
                1,
                key,
                cancellationToken);
            string text = await second.Content.ReadAsStringAsync(cancellationToken);

            second.StatusCode.ShouldBe(HttpStatusCode.Created, text);
            second.Headers.GetValues("Idempotent-Replayed").Single().ShouldBe("true");
            string body = await WaitForLessonAsync(
                stack.Anonymous,
                slug,
                json => TitleOf(json) == title,
                cancellationToken);
            TitleOf(body).ShouldBe(title);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Missing_lesson_stays_not_found()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;

            using HttpResponseMessage response = await stack.Anonymous.GetAsync("/lessons/" + Slug(), cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Published_course_is_readable_through_projection()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            PublishedCourse course = await PublishCourseAsync(cancellationToken);

            string body = await WaitForDocumentAsync(
                stack.Anonymous,
                "/courses/" + course.Slug,
                text => TitleOf(text) == course.TitlePl,
                cancellationToken);

            TitleOf(body).ShouldBe(course.TitlePl);
            Text(body, "visibility").ShouldBe("public");
            Text(body, "slug").ShouldBe(course.Slug);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task English_title_is_read_for_the_english_language()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            string slug = Slug();
            string titlePl = "Polski " + slug;
            string titleEn = "English " + slug;
            PublishedCourse course = await PublishCourseAsync(cancellationToken);
            await PublishLessonAsync(
                course.Slug,
                slug,
                titlePl,
                titleEn,
                "tresc",
                "body",
                "public",
                1,
                null,
                null,
                cancellationToken);

            string polish = await WaitForLessonAsync(
                stack.Anonymous,
                slug,
                text => TitleOf(text) == titlePl,
                cancellationToken);
            string english = await WaitForLessonAsync(
                stack.English,
                slug,
                text => TitleOf(text) == titleEn,
                cancellationToken);

            TitleOf(polish).ShouldBe(titlePl);
            TitleOf(english).ShouldBe(titleEn);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Students_lesson_is_readable_by_a_student_only()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            string slug = Slug();
            string title = "Studenci " + slug;
            PublishedCourse course = await PublishCourseAsync(cancellationToken);
            await PublishLessonAsync(course.Slug, slug, title, "tresc", "students", 1, null, cancellationToken);
            await WaitForLessonAsync(stack.Student, slug, text => TitleOf(text) == title, cancellationToken);

            using HttpResponseMessage hidden = await stack.Anonymous.GetAsync("/lessons/" + slug, cancellationToken);

            hidden.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Intro_level_is_projected_with_the_lesson()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            string slug = Slug();
            string title = "Poziom " + slug;
            PublishedCourse course = await PublishCourseAsync(cancellationToken);
            await PublishLessonAsync(
                course.Slug,
                slug,
                title,
                title,
                "tresc",
                "tresc",
                "public",
                1,
                "intro",
                null,
                cancellationToken);

            string body = await WaitForLessonAsync(
                stack.Anonymous,
                slug,
                text => TitleOf(text) == title && Text(text, "level") == "intro",
                cancellationToken);

            Text(body, "level").ShouldBe("intro");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Revised_title_replaces_the_projected_document()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            string slug = Slug();
            string first = "Pierwszy " + slug;
            string second = "Drugi " + slug;
            PublishedCourse course = await PublishCourseAsync(cancellationToken);
            await PublishLessonAsync(course.Slug, slug, first, "tresc", "public", 1, null, cancellationToken);
            LessonRead published = await WaitForReadAsync(
                stack.Anonymous,
                "/lessons/" + slug,
                text => TitleOf(text) == first,
                cancellationToken);
            await ReviseAsync(slug, published.Etag, second, "tresc", "public", 1, cancellationToken);

            string body = await WaitForLessonAsync(
                stack.Anonymous,
                slug,
                text => TitleOf(text) == second,
                cancellationToken);

            TitleOf(body).ShouldBe(second);
            body.Contains(first, StringComparison.Ordinal).ShouldBeFalse();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Revision_to_private_hides_the_projected_lesson()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            string slug = Slug();
            string title = "Publiczna " + slug;
            string hiddenTitle = "Schowana " + slug;
            PublishedCourse course = await PublishCourseAsync(cancellationToken);
            await PublishLessonAsync(course.Slug, slug, title, "tresc", "public", 1, null, cancellationToken);
            LessonRead published = await WaitForReadAsync(
                stack.Anonymous,
                "/lessons/" + slug,
                text => TitleOf(text) == title,
                cancellationToken);
            await ReviseAsync(slug, published.Etag, hiddenTitle, "tresc", "private", 1, cancellationToken);
            await WaitForLessonAsync(stack.Owner, slug, text => TitleOf(text) == hiddenTitle, cancellationToken);

            using HttpResponseMessage hidden = await stack.Anonymous.GetAsync("/lessons/" + slug, cancellationToken);

            hidden.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Second_revision_replaces_the_projected_html()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            string slug = Slug();
            string title = "Lekcja " + slug;
            const string first = "Pierwszy akapit";
            const string second = "Drugi akapit";
            PublishedCourse course = await PublishCourseAsync(cancellationToken);
            await PublishLessonAsync(course.Slug, slug, title, "start", "public", 1, null, cancellationToken);
            LessonRead published = await WaitForReadAsync(
                stack.Anonymous,
                "/lessons/" + slug,
                text => TitleOf(text) == title,
                cancellationToken);
            await ReviseAsync(slug, published.Etag, title, first, "public", 1, cancellationToken);
            LessonRead revised = await WaitForReadAsync(
                stack.Anonymous,
                "/lessons/" + slug,
                text => HtmlOf(text).Contains(first, StringComparison.Ordinal),
                cancellationToken);
            await ReviseAsync(slug, revised.Etag, title, second, "public", 1, cancellationToken);

            string body = await WaitForLessonAsync(
                stack.Anonymous,
                slug,
                text => HtmlOf(text).Contains(second, StringComparison.Ordinal),
                cancellationToken);

            HtmlOf(body).Contains(second, StringComparison.Ordinal).ShouldBeTrue();
            HtmlOf(body).Contains(first, StringComparison.Ordinal).ShouldBeFalse();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Javascript_link_is_stripped_from_the_projected_html()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            string slug = Slug();
            string title = "Link " + slug;
            const string safe = "https://jjdevhub.dev/a";
            PublishedCourse course = await PublishCourseAsync(cancellationToken);
            await PublishLessonAsync(course.Slug, slug, title, "start", "public", 1, null, cancellationToken);
            LessonRead published = await WaitForReadAsync(
                stack.Anonymous,
                "/lessons/" + slug,
                text => TitleOf(text) == title,
                cancellationToken);
            await ReviseAsync(
                slug,
                published.Etag,
                title,
                "[zly](javascript:alert(1)) i [docs](" + safe + ")",
                "public",
                1,
                cancellationToken);

            string body = await WaitForLessonAsync(
                stack.Anonymous,
                slug,
                text => HtmlOf(text).Contains(safe, StringComparison.Ordinal),
                cancellationToken);

            HtmlOf(body).Contains(safe, StringComparison.Ordinal).ShouldBeTrue();
            body.Contains("javascript:", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Stale_etag_does_not_replace_the_projection()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            string slug = Slug();
            string title = "Stabilna " + slug;
            PublishedCourse course = await PublishCourseAsync(cancellationToken);
            await PublishLessonAsync(course.Slug, slug, title, "tresc", "public", 1, null, cancellationToken);
            await WaitForLessonAsync(stack.Anonymous, slug, text => TitleOf(text) == title, cancellationToken);
            using var request = new HttpRequestMessage(HttpMethod.Put, "/lessons/" + slug);
            request.Headers.TryAddWithoutValidation("If-Match", "\"v99\"");
            request.Content = JsonContent.Create(new
            {
                titlePl = "Inna " + slug,
                titleEn = "Inna " + slug,
                bodyPl = "inna",
                bodyEn = "inna",
                visibility = "public",
                order = 1,
            });

            using HttpResponseMessage rejected = await stack.Owner.SendAsync(request, cancellationToken);
            string rejectedBody = await rejected.Content.ReadAsStringAsync(cancellationToken);
            using HttpResponseMessage read = await stack.Anonymous.GetAsync("/lessons/" + slug, cancellationToken);
            string body = await read.Content.ReadAsStringAsync(cancellationToken);

            rejected.StatusCode.ShouldBe(HttpStatusCode.PreconditionFailed, rejectedBody);
            read.StatusCode.ShouldBe(HttpStatusCode.OK);
            TitleOf(body).ShouldBe(title);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Idempotency_mismatch_keeps_the_first_projection()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            string slug = Slug();
            string title = "Pierwsza " + slug;
            string other = "Inna " + slug;
            string key = Guid.NewGuid().ToString("N");
            PublishedCourse course = await PublishCourseAsync(cancellationToken);
            await PublishLessonAsync(course.Slug, slug, title, "tresc", "public", 1, key, cancellationToken);
            using HttpResponseMessage mismatch = await PostLessonAsync(
                course.Slug,
                slug,
                other,
                "tresc",
                "public",
                1,
                key,
                cancellationToken);
            string text = await mismatch.Content.ReadAsStringAsync(cancellationToken);

            mismatch.StatusCode.ShouldBe(HttpStatusCode.Conflict, text);
            string body = await WaitForLessonAsync(
                stack.Anonymous,
                slug,
                json => TitleOf(json) == title,
                cancellationToken);
            TitleOf(body).ShouldBe(title);
            body.Contains(other, StringComparison.Ordinal).ShouldBeFalse();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Lesson_for_a_missing_course_stays_unread()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            string slug = Slug();
            using HttpResponseMessage rejected = await PostLessonAsync(
                Slug(),
                slug,
                "Brak kursu",
                "tresc",
                "public",
                1,
                null,
                cancellationToken);
            string text = await rejected.Content.ReadAsStringAsync(cancellationToken);

            rejected.StatusCode.ShouldBe(HttpStatusCode.NotFound, text);
            using HttpResponseMessage read = await stack.Anonymous.GetAsync("/lessons/" + slug, cancellationToken);
            read.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Duplicate_order_does_not_project_another_lesson()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            PublishedCourse course = await PublishCourseAsync(cancellationToken);
            string first = Slug();
            string second = Slug();
            string title = "Jedyna " + first;
            await PublishLessonAsync(course.Slug, first, title, "tresc", "public", 1, null, cancellationToken);
            using HttpResponseMessage conflict = await PostLessonAsync(
                course.Slug,
                second,
                "Druga " + second,
                "tresc",
                "public",
                1,
                null,
                cancellationToken);
            string text = await conflict.Content.ReadAsStringAsync(cancellationToken);

            conflict.StatusCode.ShouldBe(HttpStatusCode.Conflict, text);
            string body = await WaitForLessonAsync(
                stack.Anonymous,
                first,
                json => TitleOf(json) == title,
                cancellationToken);
            TitleOf(body).ShouldBe(title);
            using HttpResponseMessage other = await stack.Anonymous.GetAsync("/lessons/" + second, cancellationToken);
            other.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }

        private async Task<PublishedCourse> PublishCourseAsync(CancellationToken cancellationToken)
        {
            string category = Slug();
            string technology = Slug();
            string course = Slug();
            string titlePl = "Kurs " + course;
            string titleEn = "Course " + course;
            await CreatedAsync(
                "/categories",
                new { slug = category, titlePl = "Kategoria " + category, titleEn = "Category " + category },
                null,
                cancellationToken);
            await CreatedAsync(
                "/technologies",
                new
                {
                    slug = technology,
                    categorySlug = category,
                    titlePl = "Technologia " + technology,
                    titleEn = "Technology " + technology,
                },
                null,
                cancellationToken);
            await CreatedAsync(
                "/courses",
                new
                {
                    slug = course,
                    technologySlug = technology,
                    titlePl,
                    titleEn,
                    visibility = "public",
                },
                null,
                cancellationToken);
            return new PublishedCourse(course, titlePl, titleEn);
        }

        private Task PublishLessonAsync(
            string course,
            string slug,
            string title,
            string body,
            string visibility,
            int order,
            string? key,
            CancellationToken cancellationToken)
        {
            return PublishLessonAsync(course, slug, title, title, body, body, visibility, order, null, key, cancellationToken);
        }

        private async Task PublishLessonAsync(
            string course,
            string slug,
            string titlePl,
            string titleEn,
            string bodyPl,
            string bodyEn,
            string visibility,
            int order,
            string? level,
            string? key,
            CancellationToken cancellationToken)
        {
            using HttpResponseMessage response = await PostLessonAsync(
                course,
                slug,
                titlePl,
                titleEn,
                bodyPl,
                bodyEn,
                visibility,
                order,
                level,
                key,
                cancellationToken);
            string text = await response.Content.ReadAsStringAsync(cancellationToken);
            response.StatusCode.ShouldBe(HttpStatusCode.Created, text);
        }

        private Task<HttpResponseMessage> PostLessonAsync(
            string course,
            string slug,
            string title,
            string body,
            string visibility,
            int order,
            string? key,
            CancellationToken cancellationToken)
        {
            return PostLessonAsync(course, slug, title, title, body, body, visibility, order, null, key, cancellationToken);
        }

        private async Task<HttpResponseMessage> PostLessonAsync(
            string course,
            string slug,
            string titlePl,
            string titleEn,
            string bodyPl,
            string bodyEn,
            string visibility,
            int order,
            string? level,
            string? key,
            CancellationToken cancellationToken)
        {
            return await PostAsync(
                "/courses/" + course + "/lessons",
                new
                {
                    slug,
                    titlePl,
                    titleEn,
                    bodyPl,
                    bodyEn,
                    visibility,
                    order,
                    level,
                },
                key,
                cancellationToken);
        }

        private async Task ReviseAsync(
            string slug,
            string etag,
            string title,
            string body,
            string visibility,
            int order,
            CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(HttpMethod.Put, "/lessons/" + slug);
            request.Headers.TryAddWithoutValidation("If-Match", etag);
            request.Content = JsonContent.Create(new
            {
                titlePl = title,
                titleEn = title,
                bodyPl = body,
                bodyEn = body,
                visibility,
                order,
            });
            using HttpResponseMessage response = await stack.Owner.SendAsync(request, cancellationToken);
            string text = await response.Content.ReadAsStringAsync(cancellationToken);
            response.StatusCode.ShouldBe(HttpStatusCode.NoContent, text);
        }

        private async Task CreatedAsync(
            string path,
            object body,
            string? key,
            CancellationToken cancellationToken)
        {
            using HttpResponseMessage response = await PostAsync(path, body, key, cancellationToken);
            string text = await response.Content.ReadAsStringAsync(cancellationToken);
            response.StatusCode.ShouldBe(HttpStatusCode.Created, text);
        }

        private async Task<HttpResponseMessage> PostAsync(
            string path,
            object body,
            string? key,
            CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, path);
            request.Headers.TryAddWithoutValidation("Idempotency-Key", key ?? Guid.NewGuid().ToString("N"));
            request.Content = JsonContent.Create(body);
            return await stack.Owner.SendAsync(request, cancellationToken);
        }

        private static Task<string> WaitForLessonAsync(
            HttpClient client,
            string slug,
            Func<string, bool> ready,
            CancellationToken cancellationToken)
        {
            return WaitForDocumentAsync(client, "/lessons/" + slug, ready, cancellationToken);
        }

        private static async Task<string> WaitForDocumentAsync(
            HttpClient client,
            string path,
            Func<string, bool> ready,
            CancellationToken cancellationToken)
        {
            LessonRead read = await WaitForReadAsync(client, path, ready, cancellationToken);
            return read.Body;
        }

        private static async Task<LessonRead> WaitForReadAsync(
            HttpClient client,
            string path,
            Func<string, bool> ready,
            CancellationToken cancellationToken)
        {
            DateTimeOffset deadline = TimeProvider.System.GetUtcNow().AddSeconds(20);
            while (TimeProvider.System.GetUtcNow() < deadline)
            {
                cancellationToken.ThrowIfCancellationRequested();
                LessonRead? read = await ReadOkAsync(client, path, cancellationToken);
                if (read is not null && ready(read.Body))
                {
                    return read;
                }

                await Task.Delay(TimeSpan.FromMilliseconds(200), cancellationToken);
            }

            throw new InvalidOperationException("projekcja nie doszła");
        }

        private static async Task<LessonRead?> ReadOkAsync(
            HttpClient client,
            string path,
            CancellationToken cancellationToken)
        {
            using HttpResponseMessage response = await client.GetAsync(path, cancellationToken);
            if (response.StatusCode != HttpStatusCode.OK)
            {
                return null;
            }

            string body = await response.Content.ReadAsStringAsync(cancellationToken);
            EntityTagHeaderValue? tag = response.Headers.ETag;
            if (tag is null)
            {
                throw new InvalidOperationException("Brak ETag.");
            }

            return new LessonRead(body, tag.Tag);
        }

        private static string TitleOf(string json)
        {
            return Text(json, "title");
        }

        private static string HtmlOf(string json)
        {
            return Text(json, "html");
        }

        private static string Text(string json, string name)
        {
            using JsonDocument document = JsonDocument.Parse(json);
            string? value = document.RootElement.GetProperty(name).GetString();
            if (value is null)
            {
                throw new InvalidOperationException("Brak " + name + ".");
            }

            return value;
        }

        private static int NumberOf(string json, string name)
        {
            using JsonDocument document = JsonDocument.Parse(json);
            return document.RootElement.GetProperty(name).GetInt32();
        }

        private static string Slug()
        {
            return "l" + Guid.NewGuid().ToString("N");
        }

        private sealed record LessonRead(string Body, string Etag);

        private sealed record PublishedCourse(string Slug, string TitlePl, string TitleEn);
    }
}