using System.Net;

using Shouldly;

namespace Learning.Api.Tests
{
    public sealed class OpenApiExposureTests
    {
        [Fact]
        public async Task Scalar_and_openapi_are_absent_outside_development()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningApplicationFactory factory = LearningApplicationFactory.Production();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage scalar = await client.GetAsync("/scalar", cancellationToken);
            using HttpResponseMessage openApi = await client.GetAsync("/openapi/v1.json", cancellationToken);

            scalar.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            openApi.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }
    }
}