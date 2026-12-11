using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

using JJDevHub.Auth;
using JJDevHub.Testing;

using Learning.Contracts;
using Learning.Contracts.Catalog;
using Learning.Infrastructure.Read;

using Npgsql;

using NpgsqlTypes;

using Shouldly;

namespace Learning.Api.Tests
{
    public sealed class ReadQueriesTests(LearningApiPostgres postgres) : IClassFixture<LearningApiPostgres>
    {
        private static readonly DateTimeOffset At = new(2026, 12, 10, 8, 0, 0, TimeSpan.Zero);

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Get_lesson_reads_read_database()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            const string slug = "z-dokumentu";
            await ApplyLessonAsync(
                new LessonPublishedV1(slug, "kurs-odczytu", "Z dokumentu", "From document", "public", 1, At),
                "public",
                At,
                cancellationToken);
            using HttpClient client = postgres.CreateClient();
            postgres.Sql.Clear();

            using HttpResponseMessage response = await client.SendAsync(Get("/lessons/" + slug), cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            using JsonDocument document = JsonDocument.Parse(body);
            document.RootElement.GetProperty("title").GetString().ShouldBe("Z dokumentu");
            string sql = postgres.Sql.Text();
            sql.ShouldContain("catalog_document");
            sql.Contains("from lessons", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
            long written = await postgres.CountLessonsAsync(slug, cancellationToken);
            written.ShouldBe(0);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Get_lesson_without_level_returns_null()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            const string slug = "bez-poziomu";
            await ApplyLessonAsync(
                new LessonPublishedV1(slug, "kurs-odczytu", "Bez poziomu", "No level", "public", 1, At),
                "public",
                At,
                cancellationToken);
            using HttpClient client = postgres.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Get("/lessons/" + slug), cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            using JsonDocument document = JsonDocument.Parse(body);
            document.RootElement.GetProperty("level").ValueKind.ShouldBe(JsonValueKind.Null);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Get_lesson_returns_level_from_the_document()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            const string slug = "z-poziomem";
            string payload = ContractJson.Serialize(new LessonPublishedV2(slug, "kurs-odczytu", "Z poziomem", "With level", "public", 3, At, "core"));
            await ApplyAsync(
                new CatalogRow(CatalogKinds.Lesson, slug, payload, "public", At, false),
                cancellationToken);
            using HttpClient client = postgres.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Get("/lessons/" + slug), cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            using JsonDocument document = JsonDocument.Parse(body);
            document.RootElement.GetProperty("title").GetString().ShouldBe("Z poziomem");
            document.RootElement.GetProperty("level").GetString().ShouldBe("core");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Published_lesson_html_is_empty_until_body_is_in_the_document()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            const string slug = "bez-ciala";
            await ApplyLessonAsync(
                new LessonPublishedV1(slug, "kurs-odczytu", "Sam tytul", "Title only", "public", 2, At),
                "public",
                At,
                cancellationToken);
            using HttpClient client = postgres.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Get("/lessons/" + slug), cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            using JsonDocument document = JsonDocument.Parse(body);
            document.RootElement.GetProperty("title").GetString().ShouldBe("Sam tytul");
            document.RootElement.GetProperty("courseSlug").GetString().ShouldBe("kurs-odczytu");
            document.RootElement.GetProperty("html").GetString().ShouldBe("");
            document.RootElement.TryGetProperty("markdown", out _).ShouldBeFalse();
            document.RootElement.TryGetProperty("bodyPl", out _).ShouldBeFalse();
            document.RootElement.TryGetProperty("bodyEn", out _).ShouldBeFalse();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Revised_lesson_html_comes_from_the_document()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            const string slug = "po-rewizji";
            await ApplyLessonAsync(
                new LessonPublishedV1(slug, "kurs-odczytu", "Stara", "Old", "public", 1, At),
                "public",
                At,
                cancellationToken);
            string markdown = "# Tytul\n\n<script>alert(1)</script>";
            await ApplyAsync(
                new CatalogRow(
                    CatalogKinds.Lesson,
                    slug,
                    ContractJson.Serialize(new LessonRevisedV1(slug, "Nowa", "New", markdown, "English", "public", 2, At.AddMinutes(5))),
                    "public",
                    At.AddMinutes(5),
                    false),
                cancellationToken);
            using HttpClient client = postgres.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Get("/lessons/" + slug), cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            Header(response, "ETag").ShouldBe("\"v2\"");
            using JsonDocument document = JsonDocument.Parse(body);
            document.RootElement.GetProperty("title").GetString().ShouldBe("Nowa");
            string html = document.RootElement.GetProperty("html").GetString() ?? "";
            html.ShouldContain("<h1");
            html.Contains("<script", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
            document.RootElement.TryGetProperty("markdown", out _).ShouldBeFalse();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Post_stays_created_when_get_is_not_found_yet()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using HttpClient client = postgres.CreateClient();
            const string lesson = "{\"slug\":\"okno-lekcja\",\"titlePl\":\"Okno\",\"titleEn\":\"Window\",\"bodyPl\":\"# Tresc\",\"bodyEn\":\"# Body\",\"visibility\":\"public\",\"order\":1}";

            using HttpResponseMessage course = await client.SendAsync(Post("/courses", CourseJson("okno-kurs"), "okno-kurs"), cancellationToken);
            using HttpResponseMessage created = await client.SendAsync(Post("/courses/okno-kurs/lessons", lesson, "okno-lekcja"), cancellationToken);
            using HttpResponseMessage read = await client.SendAsync(Get("/lessons/okno-lekcja"), cancellationToken);
            string problem = await read.Content.ReadAsStringAsync(cancellationToken);

            course.StatusCode.ShouldBe(HttpStatusCode.Created);
            created.StatusCode.ShouldBe(HttpStatusCode.Created);
            read.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            TypeOf(problem).ShouldBe("learning.lesson.not_found");
            long lessons = await postgres.CountLessonsAsync("okno-lekcja", cancellationToken);
            lessons.ShouldBe(1);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Private_and_missing_lesson_share_not_found()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await ApplyLessonAsync(
                new LessonPublishedV1("lekcja-prywatna", "kurs-odczytu", "Prywatna", "Private", "private", 1, At),
                "private",
                At,
                cancellationToken);
            await ApplyLessonAsync(
                new LessonPublishedV1("lekcja-studentow", "kurs-odczytu", "Studenci", "Students", "students", 2, At),
                "students",
                At,
                cancellationToken);
            using HttpClient client = postgres.CreateClient();

            using HttpResponseMessage missing = await client.SendAsync(Get("/lessons/brak-lekcji"), cancellationToken);
            using HttpResponseMessage hidden = await client.SendAsync(Get("/lessons/lekcja-prywatna"), cancellationToken);
            using HttpResponseMessage students = await client.SendAsync(Get("/lessons/lekcja-studentow"), cancellationToken);
            string missingBody = await missing.Content.ReadAsStringAsync(cancellationToken);
            string hiddenBody = await hidden.Content.ReadAsStringAsync(cancellationToken);
            string studentsBody = await students.Content.ReadAsStringAsync(cancellationToken);

            missing.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            hidden.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            students.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            TypeOf(missingBody).ShouldBe("learning.lesson.not_found");
            TypeOf(hiddenBody).ShouldBe("learning.lesson.not_found");
            TypeOf(studentsBody).ShouldBe("learning.lesson.not_found");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Course_list_returns_public_titles_in_slug_order()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await DeleteCoursesAsync(cancellationToken);
            for (int number = 1; number <= 50; number++)
            {
                string slug = "c-" + number.ToString("00");
                await InsertCourseAsync(slug, "public", "Kurs " + slug, "Course " + slug, cancellationToken);
            }

            await InsertCourseAsync("c-hidden", "private", "Ukryty", "Hidden", cancellationToken);
            using HttpClient client = postgres.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Get("/courses"), cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            using JsonDocument document = JsonDocument.Parse(body);
            JsonElement list = document.RootElement;
            list.ValueKind.ShouldBe(JsonValueKind.Array);
            list.GetArrayLength().ShouldBe(50);
            list[0].GetProperty("slug").GetString().ShouldBe("c-01");
            list[49].GetProperty("slug").GetString().ShouldBe("c-50");
            list[0].GetProperty("title").GetString().ShouldBe("Kurs c-01");
            body.Contains("c-hidden", StringComparison.Ordinal).ShouldBeFalse();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Accept_language_selects_title_in_code()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            const string slug = "lang-pick";
            await InsertCourseAsync(slug, "public", "Polski tytul", "English title", cancellationToken);
            using HttpClient client = postgres.CreateClient();

            using HttpResponseMessage english = await client.SendAsync(Get("/courses/" + slug, "en"), cancellationToken);
            using HttpResponseMessage polish = await client.SendAsync(Get("/courses/" + slug, "pl-PL"), cancellationToken);
            using HttpResponseMessage injected = await client.SendAsync(
                Get("/courses/" + slug, "en'; DROP TABLE catalog_document;--"),
                cancellationToken);
            string englishBody = await english.Content.ReadAsStringAsync(cancellationToken);
            string polishBody = await polish.Content.ReadAsStringAsync(cancellationToken);
            string injectedBody = await injected.Content.ReadAsStringAsync(cancellationToken);

            english.StatusCode.ShouldBe(HttpStatusCode.OK);
            polish.StatusCode.ShouldBe(HttpStatusCode.OK);
            injected.StatusCode.ShouldBe(HttpStatusCode.OK);
            TitleOf(englishBody).ShouldBe("English title");
            TitleOf(polishBody).ShouldBe("Polski tytul");
            TitleOf(injectedBody).ShouldBe("Polski tytul");
            long rows = await CountDocumentsAsync(slug, cancellationToken);
            rows.ShouldBe(1);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Hidden_course_matches_missing_course()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await InsertCourseAsync("ukryty-kurs", "private", "Ukryty", "Hidden", cancellationToken);
            using HttpClient client = postgres.CreateClient();

            using HttpResponseMessage hidden = await client.SendAsync(Get("/courses/ukryty-kurs"), cancellationToken);
            using HttpResponseMessage missing = await client.SendAsync(Get("/courses/nie-ma-kursu"), cancellationToken);
            string hiddenBody = await hidden.Content.ReadAsStringAsync(cancellationToken);
            string missingBody = await missing.Content.ReadAsStringAsync(cancellationToken);

            hidden.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            missing.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            TypeOf(hiddenBody).ShouldBe("learning.course.missing");
            TypeOf(missingBody).ShouldBe("learning.course.missing");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Student_reads_students_lesson_from_the_document()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            const string slug = "lekcja-roli-student";
            await ApplyLessonAsync(
                new LessonPublishedV1(slug, "kurs-odczytu", "Dla studentow", "For students", "students", 1, At),
                "students",
                At,
                cancellationToken);
            using HttpClient client = postgres.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(GetAs("/lessons/" + slug, AuthRules.Student), cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            body.ShouldContain("Dla studentow");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Owner_reads_private_lesson_from_the_document()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            const string slug = "lekcja-roli-wlasciciel";
            await ApplyLessonAsync(
                new LessonPublishedV1(slug, "kurs-odczytu", "Prywatna rola", "Private role", "private", 1, At),
                "private",
                At,
                cancellationToken);
            using HttpClient client = postgres.CreateClient();

            using HttpResponseMessage student = await client.SendAsync(GetAs("/lessons/" + slug, AuthRules.Student), cancellationToken);
            using HttpResponseMessage owner = await client.SendAsync(GetAs("/lessons/" + slug, AuthRules.Owner), cancellationToken);
            string studentBody = await student.Content.ReadAsStringAsync(cancellationToken);
            string ownerBody = await owner.Content.ReadAsStringAsync(cancellationToken);

            student.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            TypeOf(studentBody).ShouldBe("learning.lesson.not_found");
            owner.StatusCode.ShouldBe(HttpStatusCode.OK);
            ownerBody.ShouldContain("Prywatna rola");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Owner_lists_private_course_and_student_does_not()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await InsertCourseAsync("rola-public", "public", "Publiczny", "Public", cancellationToken);
            await InsertCourseAsync("rola-students", "students", "Studencki", "Students", cancellationToken);
            await InsertCourseAsync("rola-private", "private", "Prywatny", "Private", cancellationToken);
            using HttpClient client = postgres.CreateClient();

            using HttpResponseMessage guest = await client.SendAsync(Get("/courses"), cancellationToken);
            using HttpResponseMessage student = await client.SendAsync(GetAs("/courses", AuthRules.Student), cancellationToken);
            using HttpResponseMessage owner = await client.SendAsync(GetAs("/courses", AuthRules.Owner), cancellationToken);
            string guestBody = await guest.Content.ReadAsStringAsync(cancellationToken);
            string studentBody = await student.Content.ReadAsStringAsync(cancellationToken);
            string ownerBody = await owner.Content.ReadAsStringAsync(cancellationToken);

            guest.StatusCode.ShouldBe(HttpStatusCode.OK);
            guestBody.ShouldContain("rola-public");
            guestBody.ShouldNotContain("rola-students");
            guestBody.ShouldNotContain("rola-private");
            student.StatusCode.ShouldBe(HttpStatusCode.OK);
            studentBody.ShouldContain("rola-public");
            studentBody.ShouldContain("rola-students");
            studentBody.ShouldNotContain("rola-private");
            owner.StatusCode.ShouldBe(HttpStatusCode.OK);
            ownerBody.ShouldContain("rola-private");
        }

        private async Task ApplyLessonAsync(
            LessonPublishedV1 lesson,
            string visibility,
            DateTimeOffset updatedAt,
            CancellationToken cancellationToken)
        {
            await ApplyAsync(
                new CatalogRow(CatalogKinds.Lesson, lesson.Slug, ContractJson.Serialize(lesson), visibility, updatedAt, false),
                cancellationToken);
        }

        private async Task ApplyAsync(CatalogRow row, CancellationToken cancellationToken)
        {
            await ReadSchema.ApplyAsync(postgres.ReadConnection, cancellationToken);
            var projection = new PostgresCatalogProjection(postgres.ReadConnection);
            await projection.ApplyAsync(Guid.CreateVersion7(), row, cancellationToken);
        }

        private async Task InsertCourseAsync(
            string slug,
            string visibility,
            string titlePl,
            string titleEn,
            CancellationToken cancellationToken)
        {
            await ReadSchema.ApplyAsync(postgres.ReadConnection, cancellationToken);
            string payload = ContractJson.Serialize(new CoursePublishedV1(slug, "dotnet", titlePl, titleEn, visibility, At));
            await using var connection = new NpgsqlConnection(postgres.ReadConnection);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(
                """
                INSERT INTO catalog_document (kind, slug, payload, visibility, updated_at, version)
                VALUES ('course', @slug, @payload, @visibility, @updated_at, 1)
                """,
                connection);
            command.Parameters.Add(new NpgsqlParameter("slug", slug));
            command.Parameters.Add(new NpgsqlParameter("payload", NpgsqlDbType.Jsonb) { Value = payload });
            command.Parameters.Add(new NpgsqlParameter("visibility", visibility));
            command.Parameters.Add(new NpgsqlParameter("updated_at", NpgsqlDbType.TimestampTz) { Value = At });
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        private async Task DeleteCoursesAsync(CancellationToken cancellationToken)
        {
            await ReadSchema.ApplyAsync(postgres.ReadConnection, cancellationToken);
            await using var connection = new NpgsqlConnection(postgres.ReadConnection);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand("DELETE FROM catalog_document WHERE kind = 'course'", connection);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        private async Task<long> CountDocumentsAsync(string slug, CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(postgres.ReadConnection);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(
                "SELECT COUNT(*) FROM catalog_document WHERE slug = @slug",
                connection);
            command.Parameters.Add(new NpgsqlParameter("slug", slug));
            object? scalar = await command.ExecuteScalarAsync(cancellationToken);
            if (scalar is not long count)
            {
                throw new InvalidOperationException("Brak liczby dokumentów.");
            }

            return count;
        }

        private static HttpRequestMessage Get(string path, string? language = null)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, path);
            if (language is not null)
            {
                request.Headers.TryAddWithoutValidation("Accept-Language", language);
            }

            return request;
        }

        private static HttpRequestMessage GetAs(string path, string role)
        {
            HttpRequestMessage request = Get(path);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", JwksStub.Shared.Issue(role, role));
            return request;
        }

        private static HttpRequestMessage Post(string path, string json, string key)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, path);
            request.Headers.TryAddWithoutValidation("Idempotency-Key", key);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", JwksStub.Shared.Issue(AuthRules.Owner, "owner"));
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            return request;
        }

        private static string CourseJson(string slug)
        {
            return "{\"slug\":\"" + slug + "\",\"technologySlug\":\"dotnet\",\"titlePl\":\"Podstawy\",\"titleEn\":\"Basics\",\"visibility\":\"public\"}";
        }

        private static string Header(HttpResponseMessage response, string name)
        {
            if (response.Headers.TryGetValues(name, out IEnumerable<string>? values))
            {
                foreach (string value in values)
                {
                    return value;
                }
            }

            return "";
        }

        private static string TypeOf(string json)
        {
            using JsonDocument document = JsonDocument.Parse(json);
            return document.RootElement.GetProperty("type").GetString() ?? "";
        }

        private static string TitleOf(string json)
        {
            using JsonDocument document = JsonDocument.Parse(json);
            return document.RootElement.GetProperty("title").GetString() ?? "";
        }
    }
}