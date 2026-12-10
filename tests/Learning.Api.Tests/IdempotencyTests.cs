using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

using JJDevHub.Auth;
using JJDevHub.Testing;

using Shouldly;

namespace Learning.Api.Tests
{
    public sealed class IdempotencyTests(LearningApiPostgres postgres) : IClassFixture<LearningApiPostgres>
    {
        private const string ReplayJson = "{\"slug\":\"replay\",\"technologySlug\":\"dotnet\",\"titlePl\":\"Podstawy\",\"titleEn\":\"Basics\",\"visibility\":\"public\"}";

        private const string MismatchJson = "{\"slug\":\"mismatch\",\"technologySlug\":\"dotnet\",\"titlePl\":\"Podstawy\",\"titleEn\":\"Basics\",\"visibility\":\"public\"}";

        private const string MismatchOtherJson = "{\"slug\":\"mismatch\",\"technologySlug\":\"dotnet\",\"titlePl\":\"Inne\",\"titleEn\":\"Basics\",\"visibility\":\"public\"}";

        private const string TakenJson = "{\"slug\":\"taken\",\"technologySlug\":\"dotnet\",\"titlePl\":\"Podstawy\",\"titleEn\":\"Basics\",\"visibility\":\"public\"}";

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Post_same_idempotency_key_replays_response()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using HttpClient client = postgres.CreateClient();

            using HttpResponseMessage first = await client.SendAsync(Post(ReplayJson, "replay-1"), cancellationToken);
            using HttpResponseMessage second = await client.SendAsync(Post(ReplayJson, "replay-1"), cancellationToken);

            string firstBody = await first.Content.ReadAsStringAsync(cancellationToken);
            string secondBody = await second.Content.ReadAsStringAsync(cancellationToken);

            first.StatusCode.ShouldBe(HttpStatusCode.Created);
            second.StatusCode.ShouldBe(HttpStatusCode.Created);
            firstBody.ShouldBe("");
            secondBody.ShouldBe("");
            Header(first, "Location").ShouldBe("/courses/replay");
            Header(second, "Location").ShouldBe("/courses/replay");
            Header(first, "Idempotent-Replayed").ShouldBeNull();
            Header(second, "Idempotent-Replayed").ShouldBe("true");
            long courses = await postgres.CountCoursesAsync("replay", cancellationToken);
            courses.ShouldBe(1);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Post_same_key_different_body_returns_409()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using HttpClient client = postgres.CreateClient();

            using HttpResponseMessage first = await client.SendAsync(Post(MismatchJson, "mismatch-1"), cancellationToken);
            using HttpResponseMessage second = await client.SendAsync(Post(MismatchOtherJson, "mismatch-1"), cancellationToken);
            string body = await second.Content.ReadAsStringAsync(cancellationToken);

            first.StatusCode.ShouldBe(HttpStatusCode.Created);
            second.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            using JsonDocument document = JsonDocument.Parse(body);
            document.RootElement.GetProperty("type").GetString().ShouldBe("learning.idempotency.mismatch");
            long courses = await postgres.CountCoursesAsync("mismatch", cancellationToken);
            courses.ShouldBe(1);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Post_taken_slug_with_new_key_returns_409_and_replays()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using HttpClient client = postgres.CreateClient();

            using HttpResponseMessage first = await client.SendAsync(Post(TakenJson, "taken-1"), cancellationToken);
            using HttpResponseMessage second = await client.SendAsync(Post(TakenJson, "taken-2"), cancellationToken);
            string secondBody = await second.Content.ReadAsStringAsync(cancellationToken);
            using HttpResponseMessage third = await client.SendAsync(Post(TakenJson, "taken-2"), cancellationToken);
            string thirdBody = await third.Content.ReadAsStringAsync(cancellationToken);

            first.StatusCode.ShouldBe(HttpStatusCode.Created);
            second.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            third.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            using JsonDocument secondDocument = JsonDocument.Parse(secondBody);
            secondDocument.RootElement.GetProperty("type").GetString().ShouldBe("learning.slug.taken");
            using JsonDocument thirdDocument = JsonDocument.Parse(thirdBody);
            thirdDocument.RootElement.GetProperty("type").GetString().ShouldBe("learning.slug.taken");
            Header(second, "Idempotent-Replayed").ShouldBeNull();
            Header(third, "Idempotent-Replayed").ShouldBe("true");
            long courses = await postgres.CountCoursesAsync("taken", cancellationToken);
            courses.ShouldBe(1);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Post_same_lesson_key_on_another_course_returns_mismatch()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using HttpClient client = postgres.CreateClient();
            const string lessonJson = "{\"slug\":\"intro\",\"titlePl\":\"Wstęp\",\"titleEn\":\"Intro\",\"bodyPl\":\"# Tytuł\",\"bodyEn\":\"# Title\",\"visibility\":\"public\",\"order\":0}";

            using HttpResponseMessage basics = await client.SendAsync(Post(CourseJson("basics"), "course-basics"), cancellationToken);
            using HttpResponseMessage advanced = await client.SendAsync(Post(CourseJson("advanced"), "course-advanced"), cancellationToken);
            using HttpResponseMessage first = await client.SendAsync(PostLesson("/courses/basics/lessons", lessonJson, "lesson-1"), cancellationToken);
            using HttpResponseMessage replay = await client.SendAsync(PostLesson("/courses/basics/lessons", lessonJson, "lesson-1"), cancellationToken);
            using HttpResponseMessage other = await client.SendAsync(PostLesson("/courses/advanced/lessons", lessonJson, "lesson-1"), cancellationToken);
            string otherBody = await other.Content.ReadAsStringAsync(cancellationToken);

            basics.StatusCode.ShouldBe(HttpStatusCode.Created);
            advanced.StatusCode.ShouldBe(HttpStatusCode.Created);
            first.StatusCode.ShouldBe(HttpStatusCode.Created);
            Header(first, "Location").ShouldBe("/lessons/intro");
            Header(first, "Idempotent-Replayed").ShouldBeNull();
            replay.StatusCode.ShouldBe(HttpStatusCode.Created);
            Header(replay, "Location").ShouldBe("/lessons/intro");
            Header(replay, "Idempotent-Replayed").ShouldBe("true");
            other.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            using JsonDocument document = JsonDocument.Parse(otherBody);
            document.RootElement.GetProperty("type").GetString().ShouldBe("learning.idempotency.mismatch");
        }

        private static string CourseJson(string slug)
        {
            return "{\"slug\":\"" + slug + "\",\"technologySlug\":\"dotnet\",\"titlePl\":\"Podstawy\",\"titleEn\":\"Basics\",\"visibility\":\"public\"}";
        }

        private static HttpRequestMessage PostLesson(string path, string json, string key)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, path);
            request.Headers.TryAddWithoutValidation("Idempotency-Key", key);
            request.Headers.Authorization = Owner();
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            return request;
        }

        private static HttpRequestMessage Post(string json, string key)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/courses");
            request.Headers.TryAddWithoutValidation("Idempotency-Key", key);
            request.Headers.Authorization = Owner();
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            return request;
        }

        private static AuthenticationHeaderValue Owner()
        {
            return new AuthenticationHeaderValue("Bearer", JwksStub.Shared.Issue(AuthRules.Owner, "owner"));
        }

        private static string? Header(HttpResponseMessage response, string name)
        {
            if (!response.Headers.TryGetValues(name, out IEnumerable<string>? values))
            {
                return null;
            }

            foreach (string value in values)
            {
                return value;
            }

            return null;
        }
    }
}