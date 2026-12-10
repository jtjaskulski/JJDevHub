using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using JJDevHub.Auth;
using JJDevHub.Testing;

using Learning.Domain;

using Shouldly;

namespace Learning.Api.Tests
{
    public sealed class LessonWriteTests
    {
        [Fact]
        public async Task Put_lesson_without_if_match_returns_428()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            Lesson lesson = LearningApiFactory.LessonOf("intro", Visibility.Public, "# Tytuł", 0);
            await factory.AddLessonAsync(lesson, cancellationToken);
            using HttpClient client = factory.CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Put, "/lessons/intro");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", JwksStub.Shared.Issue(AuthRules.Owner, "owner"));
            request.Content = JsonContent.Create(new
            {
                titlePl = "Nowa",
                titleEn = "New",
                bodyPl = "# Nowe",
                bodyEn = "# New",
                visibility = "private",
                order = 9,
            });

            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);
            using HttpResponseMessage read = await client.GetAsync("/lessons/intro", cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.PreconditionRequired);
            TypeOf(body).ShouldBe("learning.precondition.required");
            lesson.Version.ShouldBe(1);
            lesson.Visibility.ShouldBe(Visibility.Public);
            read.Headers.ETag.ShouldNotBeNull();
            read.Headers.ETag.Tag.ShouldBe("\"v1\"");
        }

        [Fact]
        public async Task Complete_without_student_returns_422()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            using HttpClient client = factory.CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Post, "/lessons/intro/completion");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", JwksStub.Shared.Issue(AuthRules.Student, "   "));
            request.Content = JsonContent.Create(new { studentId = "   " });

            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
            TypeOf(body).ShouldBe("learning.student.missing");
        }

        [Fact]
        public async Task Complete_twice_returns_200_and_the_first_timestamp()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            await factory.AddLessonAsync(
                LearningApiFactory.LessonOf("intro", Visibility.Private, "# Tytuł", 0),
                cancellationToken);
            using HttpClient client = factory.CreateClient();
            DateTimeOffset started = factory.Clock.GetUtcNow();

            using HttpResponseMessage first = await client.SendAsync(Completion(), cancellationToken);
            factory.Clock.Advance(TimeSpan.FromHours(2));
            using HttpResponseMessage second = await client.SendAsync(Completion(), cancellationToken);
            string firstBody = await first.Content.ReadAsStringAsync(cancellationToken);
            string secondBody = await second.Content.ReadAsStringAsync(cancellationToken);

            first.StatusCode.ShouldBe(HttpStatusCode.Created);
            second.StatusCode.ShouldBe(HttpStatusCode.OK);
            CompletedAt(firstBody).ShouldBe(started);
            CompletedAt(secondBody).ShouldBe(started);
        }

        [Fact]
        public async Task Complete_without_token_returns_401()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            using HttpClient client = factory.CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Post, "/lessons/intro/completion");
            request.Content = JsonContent.Create(new { studentId = "student" });

            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Post_technology_without_category_returns_422()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            using HttpClient client = factory.CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Post, "/technologies");
            request.Headers.TryAddWithoutValidation("Idempotency-Key", "tech-1");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", JwksStub.Shared.Issue(AuthRules.Owner, "owner"));
            request.Content = JsonContent.Create(new
            {
                slug = "dotnet",
                categorySlug = "languages",
                titlePl = "C#",
                titleEn = "C#",
            });

            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
            TypeOf(body).ShouldBe("learning.category.missing");
        }

        private static HttpRequestMessage Completion()
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/lessons/intro/completion");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", JwksStub.Shared.Issue(AuthRules.Student, "student"));
            request.Content = JsonContent.Create(new { studentId = "student" });
            return request;
        }

        private static string TypeOf(string body)
        {
            using JsonDocument document = JsonDocument.Parse(body);
            string? type = document.RootElement.GetProperty("type").GetString();
            type.ShouldNotBeNull();
            return type;
        }

        private static DateTimeOffset CompletedAt(string body)
        {
            using JsonDocument document = JsonDocument.Parse(body);
            string? raw = document.RootElement.GetProperty("completedAt").GetString();
            raw.ShouldNotBeNull();
            return DateTimeOffset.Parse(raw, System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}