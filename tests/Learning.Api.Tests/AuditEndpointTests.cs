using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

using JJDevHub.Auth;
using JJDevHub.Testing;

using Npgsql;

using Shouldly;

namespace Learning.Api.Tests
{
    public sealed class AuditVerificationTests(LearningApiPostgres postgres) : IClassFixture<LearningApiPostgres>
    {
        [Fact]
        [Trait("Category", "Integration")]
        public async Task Two_revisions_verify_as_valid()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using HttpClient client = postgres.CreateClient();
            await AuditHttp.PublishAsync(client, "audit-chain", "audit-chain-lekcja", "# Start", cancellationToken);
            await AuditHttp.ReviseAsync(client, "audit-chain-lekcja", "\"v1\"", "# Raz", 1, cancellationToken);
            using HttpResponseMessage second = await AuditHttp.ReviseAsync(client, "audit-chain-lekcja", "\"v2\"", "# Dwa", 1, cancellationToken);
            using JsonDocument document = await AuditHttp.ReadAsync(client, "/audit/verify", cancellationToken);

            second.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            document.RootElement.GetProperty("isValid").GetBoolean().ShouldBeTrue();
            document.RootElement.GetProperty("checkedCount").GetInt32().ShouldBe(2);
            document.RootElement.GetProperty("firstBrokenId").ValueKind.ShouldBe(JsonValueKind.Null);
        }
    }

    public sealed class AuditListTests(LearningApiPostgres postgres) : IClassFixture<LearningApiPostgres>
    {
        [Fact]
        [Trait("Category", "Integration")]
        public async Task Owner_revision_lists_subject()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using HttpClient client = postgres.CreateClient();
            await AuditHttp.PublishAsync(client, "audit-actor", "audit-actor-lekcja", "# Start", cancellationToken);
            using HttpResponseMessage revised = await AuditHttp.ReviseAsync(client, "audit-actor-lekcja", "\"v1\"", "# Nowa", 1, cancellationToken);
            using JsonDocument document = await AuditHttp.ReadAsync(client, "/audit", cancellationToken);

            revised.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            document.RootElement[0].GetProperty("actor").GetString().ShouldBe("owner-1");
        }
    }

    public sealed class AuditBodyTests(LearningApiPostgres postgres) : IClassFixture<LearningApiPostgres>
    {
        [Fact]
        [Trait("Category", "Integration")]
        public async Task Verify_omits_lesson_body()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using HttpClient client = postgres.CreateClient();
            await AuditHttp.PublishAsync(client, "audit-body", "audit-body-lekcja", "# Start", cancellationToken);
            using HttpResponseMessage revised = await AuditHttp.ReviseAsync(client, "audit-body-lekcja", "\"v1\"", "# TAJNE-CIASTO", 1, cancellationToken);
            string listed = await AuditHttp.BodyAsync(client, "/audit", cancellationToken);
            string verified = await AuditHttp.BodyAsync(client, "/audit/verify", cancellationToken);

            revised.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            listed.Contains("TAJNE-CIASTO", StringComparison.Ordinal).ShouldBeTrue();
            verified.Contains("TAJNE-CIASTO", StringComparison.Ordinal).ShouldBeFalse();
            verified.Contains("\"before\"", StringComparison.Ordinal).ShouldBeFalse();
        }
    }

    public sealed class AuditConflictTests(LearningApiPostgres postgres) : IClassFixture<LearningApiPostgres>
    {
        [Fact]
        [Trait("Category", "Integration")]
        public async Task Order_conflict_keeps_audit_empty()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using HttpClient client = postgres.CreateClient();
            await AuditHttp.PublishAsync(client, "audit-order", "audit-order-a", "# A", cancellationToken);
            using HttpResponseMessage other = await client.SendAsync(AuditHttp.PostLesson("audit-order", "audit-order-b", "# B", 2), cancellationToken);
            using HttpResponseMessage revised = await AuditHttp.ReviseAsync(client, "audit-order-a", "\"v1\"", "# A", 2, cancellationToken);
            using JsonDocument document = JsonDocument.Parse(await revised.Content.ReadAsStringAsync(cancellationToken));

            other.StatusCode.ShouldBe(HttpStatusCode.Created);
            revised.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            document.RootElement.GetProperty("type").GetString().ShouldBe("learning.lesson.order_taken");
            (await AuditHttp.CountAsync(postgres.WriteConnection, cancellationToken)).ShouldBe(0);
        }
    }

    internal static class AuditHttp
    {
        internal static async Task PublishAsync(HttpClient client, string courseSlug, string lessonSlug, string body, CancellationToken cancellationToken)
        {
            (await client.SendAsync(Post("/courses", CourseJson(courseSlug), courseSlug), cancellationToken)).StatusCode.ShouldBe(HttpStatusCode.Created);
            (await client.SendAsync(PostLesson(courseSlug, lessonSlug, body, 1), cancellationToken)).StatusCode.ShouldBe(HttpStatusCode.Created);
        }

        internal static Task<HttpResponseMessage> ReviseAsync(HttpClient client, string lessonSlug, string ifMatch, string body, int order, CancellationToken cancellationToken)
        {
            HttpRequestMessage request = Send(HttpMethod.Put, "/lessons/" + lessonSlug, LessonJson(body, order), null);
            request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
            return client.SendAsync(request, cancellationToken);
        }

        internal static HttpRequestMessage PostLesson(string courseSlug, string lessonSlug, string body, int order)
        {
            string json = "{\"slug\":\"" + lessonSlug + "\",\"titlePl\":\"Lekcja\",\"titleEn\":\"Lesson\",\"bodyPl\":\"" + body + "\",\"bodyEn\":\"" + body + "\",\"visibility\":\"public\",\"order\":" + order + "}";
            return Post("/courses/" + courseSlug + "/lessons", json, lessonSlug + order);
        }

        internal static async Task<JsonDocument> ReadAsync(HttpClient client, string path, CancellationToken cancellationToken)
        {
            return JsonDocument.Parse(await BodyAsync(client, path, cancellationToken));
        }

        internal static async Task<string> BodyAsync(HttpClient client, string path, CancellationToken cancellationToken)
        {
            using HttpResponseMessage response = await client.SendAsync(Send(HttpMethod.Get, path, null, null), cancellationToken);
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            return await response.Content.ReadAsStringAsync(cancellationToken);
        }

        internal static async Task<long> CountAsync(string connectionString, CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand("SELECT COUNT(*) FROM audit_entries", connection);
            object? scalar = await command.ExecuteScalarAsync(cancellationToken);
            return scalar is long count ? count : throw new InvalidOperationException("Brak liczby wpisów audytu.");
        }

        private static string CourseJson(string slug)
        {
            return "{\"slug\":\"" + slug + "\",\"technologySlug\":\"dotnet\",\"titlePl\":\"Podstawy\",\"titleEn\":\"Basics\",\"visibility\":\"public\"}";
        }

        private static string LessonJson(string body, int order)
        {
            return "{\"titlePl\":\"Nowa\",\"titleEn\":\"New\",\"bodyPl\":\"" + body + "\",\"bodyEn\":\"" + body + "\",\"visibility\":\"students\",\"order\":" + order + "}";
        }

        private static HttpRequestMessage Post(string path, string json, string key)
        {
            return Send(HttpMethod.Post, path, json, key);
        }

        private static HttpRequestMessage Send(HttpMethod method, string path, string? json, string? key)
        {
            var request = new HttpRequestMessage(method, path);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", JwksStub.Shared.Issue(AuthRules.Owner, "owner-1"));
            if (key is not null)
            {
                request.Headers.TryAddWithoutValidation("Idempotency-Key", key);
            }

            if (json is not null)
            {
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            }

            return request;
        }
    }
}