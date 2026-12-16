using System.Net;
using System.Text.Json;

using JJDevHub.Auth;

using Shouldly;

namespace Learning.Api.Tests
{
    public sealed class GraphQlExposureTests
    {
        [Fact]
        public async Task Graphql_tool_is_absent_outside_development()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningApplicationFactory factory = LearningApplicationFactory.Production();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.GetAsync("/graphql", cancellationToken);
            using HttpResponseMessage tool = await client.GetAsync("/graphql/ui", cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);
            string toolBody = await tool.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBeOneOf(HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed);
            tool.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            body.Contains("<html", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
            toolBody.Contains("<html", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
        }

        [Fact]
        public async Task Graphql_tool_is_html_in_development()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            using HttpClient client = factory.CreateClient();

            using var request = new HttpRequestMessage(HttpMethod.Get, "/graphql/ui");
            request.Headers.TryAddWithoutValidation("Accept", "text/html");
            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            body.Contains("<html", StringComparison.OrdinalIgnoreCase).ShouldBeTrue();
        }

        [Fact]
        public async Task Course_loader_does_not_reuse_another_users_courses()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            factory.AddCatalogTechnology("dotnet", "C#", "C#");
            factory.AddCatalogCourse("jawny", "dotnet", "Jawny", "Public", "public", 0);
            factory.AddCatalogCourse("ukryty", "dotnet", "Ukryty", "Private", "private", 0);
            using HttpClient client = factory.CreateClient();
            const string query = """
                query {
                  technology(slug: "dotnet") { courses { slug } }
                }
                """;

            using HttpResponseMessage guest = await client.SendAsync(GraphQlHttp.Post(query), cancellationToken);
            string guestBody = await guest.Content.ReadAsStringAsync(cancellationToken);
            using HttpResponseMessage owner = await client.SendAsync(
                GraphQlHttp.Post(query, AuthRules.Owner),
                cancellationToken);
            string ownerBody = await owner.Content.ReadAsStringAsync(cancellationToken);

            guest.StatusCode.ShouldBe(HttpStatusCode.OK);
            owner.StatusCode.ShouldBe(HttpStatusCode.OK);
            using JsonDocument guestDocument = JsonDocument.Parse(guestBody);
            using JsonDocument ownerDocument = JsonDocument.Parse(ownerBody);
            JsonElement guestCourses = guestDocument.RootElement.GetProperty("data").GetProperty("technology").GetProperty("courses");
            JsonElement ownerCourses = ownerDocument.RootElement.GetProperty("data").GetProperty("technology").GetProperty("courses");
            guestCourses.GetArrayLength().ShouldBe(1);
            guestCourses[0].GetProperty("slug").GetString().ShouldBe("jawny");
            ownerCourses.GetArrayLength().ShouldBe(2);
        }
    }
}