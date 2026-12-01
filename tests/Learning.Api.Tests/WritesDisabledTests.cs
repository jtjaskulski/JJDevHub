using System.Net;
using System.Text;

using Shouldly;

namespace Learning.Api.Tests
{
    public sealed class WritesDisabledTests
    {
        [Fact]
        public async Task Post_when_writes_disabled_returns_404()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var courses = new MemoryCourseRepository();
            var unitOfWork = new MemoryUnitOfWork();
            await using LearningApplicationFactory factory = LearningApplicationFactory.InMemory(courses, unitOfWork, false);
            using HttpClient client = factory.CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Post, "/courses");
            request.Headers.TryAddWithoutValidation("Idempotency-Key", "disabled-1");
            request.Content = new StringContent(
                "{\"slug\":\"basics\",\"technologySlug\":\"dotnet\",\"titlePl\":\"Podstawy\",\"titleEn\":\"Basics\",\"visibility\":\"public\"}",
                Encoding.UTF8,
                "application/json");

            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            body.ShouldBe("");
            courses.Count.ShouldBe(0);
            unitOfWork.Saves.ShouldBe(0);
        }
    }
}