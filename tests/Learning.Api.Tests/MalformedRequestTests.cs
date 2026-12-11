using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

using JJDevHub.Auth;
using JJDevHub.Testing;

using Shouldly;

namespace Learning.Api.Tests
{
    public sealed class MalformedRequestTests
    {
        private const string MissingTitleJson = "{\"slug\":\"basics\",\"technologySlug\":\"dotnet\",\"titleEn\":\"Basics\",\"visibility\":\"public\"}";

        private const string NullTitleJson = "{\"slug\":\"one-language\",\"technologySlug\":\"dotnet\",\"titlePl\":null,\"titleEn\":\"Basics\",\"visibility\":\"public\"}";

        [Fact]
        public async Task Malformed_json_returns_400_and_keeps_correlation_id()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var courses = new MemoryCourseRepository();
            var unitOfWork = new MemoryUnitOfWork();
            await using LearningApplicationFactory factory = LearningApplicationFactory.InMemory(courses, unitOfWork);
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage generated = await client.SendAsync(Malformed(null), cancellationToken);
            string generatedBody = await generated.Content.ReadAsStringAsync(cancellationToken);
            string generatedId = generated.Headers.GetValues("X-Correlation-Id").Single();

            generated.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            Guid.TryParseExact(generatedId, "N", out _).ShouldBeTrue();
            using JsonDocument generatedDocument = JsonDocument.Parse(generatedBody);
            generatedDocument.RootElement.GetProperty("type").GetString().ShouldBe("learning.request.malformed");
            generatedDocument.RootElement.GetProperty("correlationId").GetString().ShouldBe(generatedId);

            using HttpResponseMessage echoed = await client.SendAsync(Malformed("abc123"), cancellationToken);
            string echoedBody = await echoed.Content.ReadAsStringAsync(cancellationToken);

            echoed.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            echoed.Headers.GetValues("X-Correlation-Id").Single().ShouldBe("abc123");
            using JsonDocument echoedDocument = JsonDocument.Parse(echoedBody);
            echoedDocument.RootElement.GetProperty("correlationId").GetString().ShouldBe("abc123");
            courses.Count.ShouldBe(0);
        }

        [Fact]
        public async Task Malformed_json_outside_development_returns_problem_details()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var courses = new MemoryCourseRepository();
            var unitOfWork = new MemoryUnitOfWork();
            await using LearningApplicationFactory factory = LearningApplicationFactory.InMemory(courses, unitOfWork, "Production");
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Malformed(null), cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);
            string correlationId = response.Headers.GetValues("X-Correlation-Id").Single();

            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            using JsonDocument document = JsonDocument.Parse(body);
            document.RootElement.GetProperty("type").GetString().ShouldBe("learning.request.malformed");
            document.RootElement.GetProperty("correlationId").GetString().ShouldBe(correlationId);
            courses.Count.ShouldBe(0);
        }

        [Fact]
        public async Task Missing_title_returns_400()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var courses = new MemoryCourseRepository();
            var unitOfWork = new MemoryUnitOfWork();
            await using LearningApplicationFactory factory = LearningApplicationFactory.InMemory(courses, unitOfWork, "Production");
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Course(MissingTitleJson, "missing-title"), cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            using JsonDocument document = JsonDocument.Parse(body);
            document.RootElement.GetProperty("type").GetString().ShouldBe("learning.request.malformed");
            courses.Count.ShouldBe(0);
        }

        [Fact]
        public async Task Null_title_reaches_the_handler()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var courses = new MemoryCourseRepository();
            var unitOfWork = new MemoryUnitOfWork();
            await using LearningApplicationFactory factory = LearningApplicationFactory.InMemory(courses, unitOfWork, "Production");
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Course(NullTitleJson, "null-title"), cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Created);
            response.Headers.GetValues("Location").Single().ShouldBe("/courses/one-language");
            courses.Count.ShouldBe(1);
        }

        [Fact]
        public async Task Malformed_json_without_token_returns_401()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var courses = new MemoryCourseRepository();
            var unitOfWork = new MemoryUnitOfWork();
            await using LearningApplicationFactory factory = LearningApplicationFactory.InMemory(courses, unitOfWork);
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Malformed(null, owner: false), cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            body.ShouldBe("");
            courses.Count.ShouldBe(0);
            unitOfWork.Saves.ShouldBe(0);
        }

        private static HttpRequestMessage Malformed(string? correlationId, bool owner = true)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/courses");
            request.Headers.TryAddWithoutValidation("Idempotency-Key", "malformed-1");
            if (owner)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", JwksStub.Shared.Issue(AuthRules.Owner, "owner"));
            }
            if (correlationId is not null)
            {
                request.Headers.TryAddWithoutValidation("X-Correlation-Id", correlationId);
            }

            request.Content = new StringContent("{", Encoding.UTF8, "application/json");
            return request;
        }

        private static HttpRequestMessage Course(string json, string key)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/courses");
            request.Headers.TryAddWithoutValidation("Idempotency-Key", key);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", JwksStub.Shared.Issue(AuthRules.Owner, "owner"));
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            return request;
        }
    }
}