using System.Net;
using System.Text.Json;

using JJDevHub.Auth;

using Learning.Contracts;
using Learning.Contracts.Catalog;
using Learning.Infrastructure.Read;

using Npgsql;

using NpgsqlTypes;

using Shouldly;

namespace Learning.Api.Tests
{
    public sealed class GraphQlTests(LearningApiPostgres postgres) : IClassFixture<LearningApiPostgres>
    {
        private static readonly DateTimeOffset At = new(2026, 12, 16, 8, 0, 0, TimeSpan.Zero);

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Two_technologies_load_courses_in_one_query()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await InsertTechnologyAsync("graphql-a", "A", "A", cancellationToken);
            await InsertTechnologyAsync("graphql-b", "B", "B", cancellationToken);
            await InsertCourseAsync("graphql-a-kurs", "graphql-a", "public", "Kurs A", "Course A", cancellationToken);
            await InsertCourseAsync("graphql-b-kurs", "graphql-b", "public", "Kurs B", "Course B", cancellationToken);
            using HttpClient client = postgres.CreateClient();
            postgres.CourseReads.Reset();
            const string query = """
                query {
                  first: technology(slug: "graphql-a") { courses { slug } }
                  second: technology(slug: "graphql-b") { courses { slug } }
                }
                """;

            using HttpResponseMessage response = await client.SendAsync(GraphQlHttp.Post(query), cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            body.ShouldContain("graphql-a-kurs");
            body.ShouldContain("graphql-b-kurs");
            postgres.CourseReads.Count.ShouldBe(1);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Courses_for_two_technologies_use_one_sql()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await InsertTechnologyAsync("graphql-sql-a", "A", "A", cancellationToken);
            await InsertTechnologyAsync("graphql-sql-b", "B", "B", cancellationToken);
            await InsertCourseAsync("graphql-sql-a-kurs", "graphql-sql-a", "public", "Kurs A", "Course A", cancellationToken);
            await InsertCourseAsync("graphql-sql-b-kurs", "graphql-sql-b", "public", "Kurs B", "Course B", cancellationToken);
            using HttpClient client = postgres.CreateClient();
            postgres.Sql.Clear();
            const string query = """
                query {
                  first: technology(slug: "graphql-sql-a") { courses { slug } }
                  second: technology(slug: "graphql-sql-b") { courses { slug } }
                }
                """;

            using HttpResponseMessage response = await client.SendAsync(GraphQlHttp.Post(query), cancellationToken);
            string sql = postgres.Sql.Text();

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            CourseCommands(sql).ShouldBe(1, sql);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Guest_omits_private_course_and_private_lessons()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await InsertTechnologyAsync("graphql-vis", "Widoczna", "Visible", cancellationToken);
            await InsertCourseAsync("graphql-vis-public", "graphql-vis", "public", "Publiczny", "Public", cancellationToken);
            await InsertCourseAsync("graphql-vis-private", "graphql-vis", "private", "Prywatny", "Private", cancellationToken);
            await InsertLessonAsync(
                "graphql-vis-public-lesson",
                "graphql-vis-public",
                "public",
                "Jawna",
                "Public lesson",
                cancellationToken);
            await InsertLessonAsync(
                "graphql-vis-private-lesson",
                "graphql-vis-public",
                "private",
                "sekret-lekcji-prywatnej",
                "Secret lesson",
                cancellationToken);
            using HttpClient client = postgres.CreateClient();
            const string query = """
                query {
                  technology(slug: "graphql-vis") {
                    courses { slug lessonCount }
                  }
                }
                """;

            using HttpResponseMessage response = await client.SendAsync(GraphQlHttp.Post(query), cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            using JsonDocument document = JsonDocument.Parse(body);
            JsonElement courses = document.RootElement.GetProperty("data").GetProperty("technology").GetProperty("courses");
            courses.GetArrayLength().ShouldBe(1);
            courses[0].GetProperty("slug").GetString().ShouldBe("graphql-vis-public");
            courses[0].GetProperty("lessonCount").GetInt32().ShouldBe(1);
            body.ShouldNotContain("graphql-vis-private");
            body.ShouldNotContain("sekret-lekcji-prywatnej");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Owner_sees_private_course_and_private_lessons()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await InsertTechnologyAsync("graphql-own", "Wlasna", "Owned", cancellationToken);
            await InsertCourseAsync("graphql-own-public", "graphql-own", "public", "Publiczny", "Public", cancellationToken);
            await InsertCourseAsync("graphql-own-private", "graphql-own", "private", "Prywatny", "Private", cancellationToken);
            await InsertLessonAsync(
                "graphql-own-public-lesson",
                "graphql-own-public",
                "public",
                "Jawna",
                "Public lesson",
                cancellationToken);
            await InsertLessonAsync(
                "graphql-own-private-lesson",
                "graphql-own-public",
                "private",
                "Ukryta",
                "Hidden lesson",
                cancellationToken);
            using HttpClient client = postgres.CreateClient();
            const string query = """
                query {
                  technology(slug: "graphql-own") {
                    courses { slug lessonCount }
                  }
                }
                """;

            using HttpResponseMessage response = await client.SendAsync(
                GraphQlHttp.Post(query, AuthRules.Owner),
                cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            using JsonDocument document = JsonDocument.Parse(body);
            JsonElement courses = document.RootElement.GetProperty("data").GetProperty("technology").GetProperty("courses");
            courses.GetArrayLength().ShouldBe(2);
            LessonCount(courses, "graphql-own-public").ShouldBe(2);
            LessonCount(courses, "graphql-own-private").ShouldBe(0);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Get_courses_still_returns_the_public_course()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await InsertCourseAsync("graphql-rest-public", "graphql-rest", "public", "Rest", "Rest", cancellationToken);
            using HttpClient client = postgres.CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Get, "/courses");

            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            body.ShouldContain("graphql-rest-public");
        }

        private static int LessonCount(JsonElement courses, string slug)
        {
            foreach (JsonElement course in courses.EnumerateArray())
            {
                if (course.GetProperty("slug").GetString() == slug)
                {
                    return course.GetProperty("lessonCount").GetInt32();
                }
            }

            throw new InvalidOperationException("Brak kursu " + slug + ".");
        }

        private static int CourseCommands(string sql)
        {
            int copies = 0;
            int start = 0;
            const string marker = "Executing command:";
            while (true)
            {
                int found = sql.IndexOf(marker, start, StringComparison.Ordinal);
                if (found < 0)
                {
                    return copies / 2;
                }

                int next = sql.IndexOf(marker, found + marker.Length, StringComparison.Ordinal);
                int end = next < 0 ? sql.Length : next;
                if (sql[found..end].Contains("LessonCount", StringComparison.Ordinal))
                {
                    copies++;
                }

                start = found + marker.Length;
            }
        }

        private async Task InsertTechnologyAsync(
            string slug,
            string namePl,
            string nameEn,
            CancellationToken cancellationToken)
        {
            string payload = ContractJson.Serialize(new TechnologyPublishedV1(slug, namePl, nameEn, "languages", At));
            await InsertAsync("technology", slug, payload, "public", cancellationToken);
        }

        private async Task InsertCourseAsync(
            string slug,
            string technologySlug,
            string visibility,
            string titlePl,
            string titleEn,
            CancellationToken cancellationToken)
        {
            string payload = ContractJson.Serialize(
                new CoursePublishedV1(slug, technologySlug, titlePl, titleEn, visibility, At));
            await InsertAsync("course", slug, payload, visibility, cancellationToken);
        }

        private async Task InsertLessonAsync(
            string slug,
            string courseSlug,
            string visibility,
            string titlePl,
            string titleEn,
            CancellationToken cancellationToken)
        {
            string payload = ContractJson.Serialize(
                new LessonPublishedV2(slug, courseSlug, titlePl, titleEn, visibility, 1, At, null));
            await InsertAsync("lesson", slug, payload, visibility, cancellationToken);
        }

        private async Task InsertAsync(
            string kind,
            string slug,
            string payload,
            string visibility,
            CancellationToken cancellationToken)
        {
            await ReadSchema.ApplyAsync(postgres.ReadConnection, cancellationToken);
            await using var connection = new NpgsqlConnection(postgres.ReadConnection);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(
                """
                INSERT INTO catalog_document (kind, slug, payload, visibility, updated_at, version)
                VALUES (@kind, @slug, @payload, @visibility, @updated_at, 1)
                """,
                connection);
            command.Parameters.Add(new NpgsqlParameter("kind", kind));
            command.Parameters.Add(new NpgsqlParameter("slug", slug));
            command.Parameters.Add(new NpgsqlParameter("payload", NpgsqlDbType.Jsonb) { Value = payload });
            command.Parameters.Add(new NpgsqlParameter("visibility", visibility));
            command.Parameters.Add(new NpgsqlParameter("updated_at", NpgsqlDbType.TimestampTz) { Value = At });
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }
}