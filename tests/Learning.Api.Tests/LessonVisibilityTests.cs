using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Learning.Domain;

using Shouldly;

namespace Learning.Api.Tests
{
    public sealed class LessonVisibilityTests
    {
        private const string PrivateBody = "sekret-prywatnej-lekcji";

        private const string PublicBody = "```csharp\nConsole.WriteLine();\n```";

        private const string StudentsBody = "tylko-dla-studentow";

        [Fact]
        public async Task Get_private_lesson_returns_not_found()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            await factory.AddLessonAsync(
                LearningApiFactory.LessonOf("intro", Visibility.Private, PrivateBody, 0),
                cancellationToken);
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.GetAsync("/lessons/intro", cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            TypeOf(body).ShouldBe("learning.lesson.not_found");
            body.ShouldNotContain(PrivateBody);
        }

        [Fact]
        public async Task Get_unknown_lesson_returns_not_found()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.GetAsync("/lessons/brak", cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            TypeOf(body).ShouldBe("learning.lesson.not_found");
        }

        [Fact]
        public async Task Get_students_lesson_returns_not_found()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            await factory.AddLessonAsync(
                LearningApiFactory.LessonOf("intro", Visibility.Students, StudentsBody, 0),
                cancellationToken);
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.GetAsync("/lessons/intro", cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            TypeOf(body).ShouldBe("learning.lesson.not_found");
            body.ShouldNotContain(StudentsBody);
        }

        [Fact]
        public async Task Get_public_lesson_returns_html()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            await factory.AddLessonAsync(
                LearningApiFactory.LessonOf("intro", Visibility.Public, PublicBody, 1),
                cancellationToken);
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.GetAsync("/lessons/intro", cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            using JsonDocument document = JsonDocument.Parse(body);
            string html = document.RootElement.GetProperty("html").GetString() ?? "";
            (html.Contains("<pre", StringComparison.Ordinal) || html.Contains("<code", StringComparison.Ordinal)).ShouldBeTrue();
            html.ShouldContain("Console.WriteLine");
            document.RootElement.TryGetProperty("bodyPl", out _).ShouldBeFalse();
            document.RootElement.TryGetProperty("markdown", out _).ShouldBeFalse();
            document.RootElement.GetProperty("visibility").GetString().ShouldBe("public");
            document.RootElement.GetProperty("order").GetInt32().ShouldBe(1);
            body.Contains("```", StringComparison.Ordinal).ShouldBeFalse();
        }

        [Fact]
        public async Task Get_public_lesson_omits_private_body()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            await factory.AddLessonAsync(
                LearningApiFactory.LessonOf("intro", Visibility.Public, PublicBody, 0),
                cancellationToken);
            await factory.AddLessonAsync(
                LearningApiFactory.LessonOf("sekret", Visibility.Private, PrivateBody, 1),
                cancellationToken);
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.GetAsync("/lessons/intro", cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            using JsonDocument document = JsonDocument.Parse(body);
            string html = document.RootElement.GetProperty("html").GetString() ?? "";
            html.ShouldContain("Console.WriteLine");
            document.RootElement.TryGetProperty("bodyPl", out _).ShouldBeFalse();
            body.ShouldNotContain(PrivateBody);
        }

        [Fact]
        public async Task Get_expose_all_keeps_private_lesson_hidden()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory(exposeAll: true);
            await factory.AddLessonAsync(
                LearningApiFactory.LessonOf("intro", Visibility.Private, PrivateBody, 0),
                cancellationToken);
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.GetAsync("/lessons/intro", cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            TypeOf(body).ShouldBe("learning.lesson.not_found");
            body.ShouldNotContain(PrivateBody);
        }

        private static string TypeOf(string body)
        {
            using JsonDocument document = JsonDocument.Parse(body);
            string? type = document.RootElement.GetProperty("type").GetString();
            type.ShouldNotBeNull();
            return type;
        }
    }
}