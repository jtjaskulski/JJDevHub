using System.Net;
using System.Net.Http.Headers;
using System.Text;

using JJDevHub.Auth;
using JJDevHub.Shared.Kernel;
using JJDevHub.Testing;

using Learning.Domain;

using Shouldly;

namespace Learning.Api.Tests
{
    public sealed class CourseWriteTests
    {
        [Fact]
        public async Task Put_without_if_match_returns_428()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Course course = SeededCourse();
            var courses = new MemoryCourseRepository();
            var unitOfWork = new MemoryUnitOfWork();
            await courses.AddAsync(course, cancellationToken);
            await using LearningApplicationFactory factory = LearningApplicationFactory.InMemory(courses, unitOfWork);
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Revise("Nowe", "New", null), cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.PreconditionRequired);
            course.Version.ShouldBe(1);
            course.Name.Polish.ShouldBe("Podstawy");
            unitOfWork.Saves.ShouldBe(0);
        }

        [Fact]
        public async Task Put_with_stale_if_match_returns_412()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Course course = SeededCourse();
            var courses = new MemoryCourseRepository();
            var unitOfWork = new MemoryUnitOfWork();
            await courses.AddAsync(course, cancellationToken);
            await using LearningApplicationFactory factory = LearningApplicationFactory.InMemory(courses, unitOfWork);
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Revise("Nowe", "New", "\"v9\""), cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.PreconditionFailed);
            course.Version.ShouldBe(1);
            course.Name.Polish.ShouldBe("Podstawy");
            unitOfWork.Saves.ShouldBe(0);
        }

        private static Course SeededCourse()
        {
            Result<Slug> slug = Slug.Create("basics");
            Result<Slug> technology = Slug.Create("dotnet");
            Result<LocalizedText> title = LocalizedText.Create("Podstawy", "Basics");
            if (!slug.IsSuccess || !technology.IsSuccess || !title.IsSuccess)
            {
                throw new InvalidOperationException("learning.seed.invalid");
            }

            Result<Course> course = Course.Publish(slug.Value, title.Value, technology.Value, Visibility.Public, TimeProvider.System);
            if (!course.IsSuccess)
            {
                throw new InvalidOperationException(course.Error.Code);
            }

            return course.Value;
        }

        private static HttpRequestMessage Revise(string titlePl, string titleEn, string? ifMatch)
        {
            var request = new HttpRequestMessage(HttpMethod.Put, "/courses/basics");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", JwksStub.Shared.Issue(AuthRules.Owner, "owner"));
            request.Content = new StringContent(
                "{\"titlePl\":\"" + titlePl + "\",\"titleEn\":\"" + titleEn + "\"}",
                Encoding.UTF8,
                "application/json");
            if (ifMatch is not null)
            {
                request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
            }

            return request;
        }
    }
}