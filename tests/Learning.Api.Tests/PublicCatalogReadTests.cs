using System.Net;
using System.Text.Json;

using Learning.Domain;

using Shouldly;

namespace Learning.Api.Tests
{
    public sealed class PublicCatalogReadTests
    {
        [Fact]
        public async Task Unknown_technology_is_not_found_without_a_name()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            factory.AddCatalogTechnology("dotnet", "sekret-nazwy", "secret-name");
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.GetAsync("/technologies/brak", cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            TypeOf(body).ShouldBe("learning.technology.missing");
            body.ShouldNotContain("sekret-nazwy");
            body.ShouldNotContain("secret-name");
        }

        [Fact]
        public async Task Course_lessons_return_the_title_and_a_missing_course_is_not_found()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            factory.AddCatalogCourse("basics", "dotnet", "Kurs", "Course", "public", 1);
            await factory.AddLessonAsync(
                LearningApiFactory.LessonOf("intro", Visibility.Public, "# Tresc", 0),
                cancellationToken);
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage listed = await client.GetAsync("/courses/basics/lessons", cancellationToken);
            string listedBody = await listed.Content.ReadAsStringAsync(cancellationToken);
            using HttpResponseMessage missing = await client.GetAsync("/courses/brak/lessons", cancellationToken);
            string missingBody = await missing.Content.ReadAsStringAsync(cancellationToken);

            listed.StatusCode.ShouldBe(HttpStatusCode.OK);
            listedBody.ShouldContain("Wstęp");
            listedBody.ShouldContain("intro");
            missing.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            TypeOf(missingBody).ShouldBe("learning.course.missing");
            missingBody.ShouldNotContain("Wstęp");
        }

        private static string TypeOf(string body)
        {
            using JsonDocument document = JsonDocument.Parse(body);
            return document.RootElement.GetProperty("type").GetString() ?? "";
        }
    }
}