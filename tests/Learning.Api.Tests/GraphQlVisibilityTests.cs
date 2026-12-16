using System.Net;
using System.Text.Json;

using JJDevHub.Shared.Kernel;

using Learning.Domain;

using Shouldly;

namespace Learning.Api.Tests
{
    public sealed class GraphQlVisibilityTests
    {
        [Fact]
        public async Task Guest_hidden_lesson_returns_not_found_without_the_title()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            Lesson lesson = HiddenLesson();
            await factory.AddLessonAsync(lesson, cancellationToken);
            using HttpClient client = factory.CreateClient();
            const string query = """
                query {
                  lesson(slug: "ukryta") { slug title }
                }
                """;

            using HttpResponseMessage response = await client.SendAsync(GraphQlHttp.Post(query), cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK, body);
            GraphQlHttp.ErrorCode(body).ShouldBe("learning.lesson.not_found");
            using JsonDocument document = JsonDocument.Parse(body);
            document.RootElement.GetProperty("data").GetProperty("lesson").ValueKind.ShouldBe(JsonValueKind.Null);
            body.ShouldNotContain("sekret-tytulu-lekcji");
        }

        private static Lesson HiddenLesson()
        {
            Result<Slug> lessonSlug = Slug.Create("ukryta");
            Result<Slug> courseSlug = Slug.Create("basics");
            Result<LocalizedText> title = LocalizedText.Create("sekret-tytulu-lekcji", "secret-lesson-title");
            Result<LocalizedText> body = LocalizedText.Create("tresc", "body");
            if (!lessonSlug.IsSuccess || !courseSlug.IsSuccess || !title.IsSuccess || !body.IsSuccess)
            {
                throw new InvalidOperationException("learning.lesson.invalid");
            }

            Result<Lesson> published = Lesson.Publish(
                lessonSlug.Value,
                title.Value,
                body.Value,
                courseSlug.Value,
                Visibility.Private,
                1,
                TimeProvider.System);
            if (!published.IsSuccess)
            {
                throw new InvalidOperationException(published.Error.Code);
            }

            return published.Value;
        }
    }
}