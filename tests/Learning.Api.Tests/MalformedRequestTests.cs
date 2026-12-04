using System.Net;
using System.Text;
using System.Text.Json;

using Shouldly;

namespace Learning.Api.Tests
{
    public sealed class MalformedRequestTests
    {
        [Fact]
        public async Task Malformed_json_returns_400_and_keeps_correlation_id()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var courses = new MemoryCourseRepository();
            var unitOfWork = new MemoryUnitOfWork();
            await using LearningApplicationFactory factory = LearningApplicationFactory.InMemory(courses, unitOfWork, true);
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

        private static HttpRequestMessage Malformed(string? correlationId)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/courses");
            request.Headers.TryAddWithoutValidation("Idempotency-Key", "malformed-1");
            if (correlationId is not null)
            {
                request.Headers.TryAddWithoutValidation("X-Correlation-Id", correlationId);
            }

            request.Content = new StringContent("{", Encoding.UTF8, "application/json");
            return request;
        }
    }
}