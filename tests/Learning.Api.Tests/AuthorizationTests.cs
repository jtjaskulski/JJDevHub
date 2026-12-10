using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

using JJDevHub.Auth;
using JJDevHub.Testing;

using Learning.Domain;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Shouldly;

namespace Learning.Api.Tests
{
    public sealed class AuthorizationTests
    {
        [Fact]
        public async Task Student_cannot_publish_course()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Post("/courses", CourseJson("basics"), AuthRules.Student, "student-1"), cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task Owner_publish_reaches_body_validation()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            factory.AllowTechnology("dotnet");
            using HttpClient client = factory.CreateClient();
            const string json = "{\"slug\":\"\",\"technologySlug\":\"dotnet\",\"titlePl\":\"A\",\"titleEn\":\"B\",\"visibility\":\"public\"}";

            using HttpResponseMessage response = await client.SendAsync(Post("/courses", json, AuthRules.Owner, "owner-1"), cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldNotBe(HttpStatusCode.Unauthorized);
            response.StatusCode.ShouldNotBe(HttpStatusCode.Forbidden);
            TypeOf(body).ShouldBe("learning.slug.invalid");
        }

        [Fact]
        public async Task Guest_catalog_write_is_unauthorized()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage category = await client.PostAsync("/categories", Json("{}"), cancellationToken);
            using HttpResponseMessage technology = await client.PostAsync("/technologies", Json("{}"), cancellationToken);
            using HttpResponseMessage course = await client.PostAsync("/courses", Json("{}"), cancellationToken);
            using HttpResponseMessage lesson = await client.PutAsync("/lessons/intro", Json("{}"), cancellationToken);
            using HttpResponseMessage revised = await client.PutAsync("/courses/intro", Json("{}"), cancellationToken);

            category.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            technology.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            course.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            lesson.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            revised.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Owner_cannot_complete_lesson()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                Post("/lessons/intro/completion", "{}", AuthRules.Owner, "owner-1"),
                cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task Student_completes_lesson_from_subject()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            await factory.AddLessonAsync(LearningApiFactory.LessonOf("intro", Visibility.Public, "tresc", 0), cancellationToken);
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                Post("/lessons/intro/completion", "{\"studentId\":\"other-person\"}", AuthRules.Student, "student-sub"),
                cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Created);
            factory.HasProgress("student-sub", "intro").ShouldBeTrue();
            factory.HasProgress("other-person", "intro").ShouldBeFalse();
        }

        [Fact]
        public async Task Guest_completion_is_unauthorized()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.PostAsync("/lessons/intro/completion", Json("{}"), cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Tampered_token_on_public_get_is_unauthorized()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            const string text = "jawna-tresc-lekcji";
            await factory.AddLessonAsync(LearningApiFactory.LessonOf("intro", Visibility.Public, text, 0), cancellationToken);
            using JwksStub other = JwksStub.Start();
            string token = other.Issue(
                AuthRules.Owner,
                "person",
                JwksStub.Shared.Authority,
                AuthRules.Audience,
                DateTimeOffset.UtcNow.AddMinutes(15));
            using HttpClient client = factory.CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Get, "/lessons/intro");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            body.ShouldNotContain(text);
        }

        [Fact]
        public async Task Expired_token_is_unauthorized()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            string token = JwksStub.Shared.Issue(
                AuthRules.Owner,
                "owner-1",
                JwksStub.Shared.Authority,
                AuthRules.Audience,
                DateTimeOffset.UtcNow.AddMinutes(-2));
            using HttpClient client = factory.CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Post, "/courses");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Content = Json("{}");

            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Wrong_audience_is_unauthorized()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            string token = JwksStub.Shared.Issue(
                AuthRules.Owner,
                "owner-1",
                JwksStub.Shared.Authority,
                "other",
                DateTimeOffset.UtcNow.AddMinutes(15));
            using HttpClient client = factory.CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Get, "/lessons/intro");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Student_reads_students_lesson()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            const string text = "tylko-dla-studentow";
            await factory.AddLessonAsync(LearningApiFactory.LessonOf("intro", Visibility.Students, text, 0), cancellationToken);
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Get("/lessons/intro", AuthRules.Student, "student-1"), cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            body.ShouldContain(text);
        }

        [Fact]
        public async Task Owner_reads_private_lesson()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            const string text = "sekret-wlasciciela";
            await factory.AddLessonAsync(LearningApiFactory.LessonOf("intro", Visibility.Private, text, 0), cancellationToken);
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Get("/lessons/intro", AuthRules.Owner, "owner-1"), cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            body.ShouldContain(text);
        }

        [Fact]
        public async Task Student_private_lesson_matches_missing_lesson()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            const string text = "sekret-prywatnej-lekcji";
            await factory.AddLessonAsync(LearningApiFactory.LessonOf("intro", Visibility.Private, text, 0), cancellationToken);
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage hidden = await client.SendAsync(Get("/lessons/intro", AuthRules.Student, "student-1"), cancellationToken);
            using HttpResponseMessage missing = await client.SendAsync(Get("/lessons/brak", AuthRules.Student, "student-1"), cancellationToken);
            string hiddenBody = await hidden.Content.ReadAsStringAsync(cancellationToken);
            string missingBody = await missing.Content.ReadAsStringAsync(cancellationToken);

            hidden.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            missing.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            TypeOf(hiddenBody).ShouldBe("learning.lesson.not_found");
            TypeOf(missingBody).ShouldBe("learning.lesson.not_found");
            hiddenBody.ShouldNotContain(text);
        }

        [Fact]
        public async Task Endpoints_require_named_policy_or_anonymous()
        {
            await using var factory = new LearningApiFactory();
            EndpointDataSource source = factory.Services.GetRequiredService<EndpointDataSource>();
            var missing = new List<string>();
            foreach (Endpoint endpoint in source.Endpoints)
            {
                if (endpoint is not RouteEndpoint route)
                {
                    continue;
                }

                if (HasAnonymous(route) || HasPolicy(route))
                {
                    continue;
                }

                missing.Add(route.RoutePattern.RawText ?? route.DisplayName ?? "?");
            }

            missing.ShouldBeEmpty();
        }

        [Fact]
        public async Task Jwt_options_use_one_minute_skew()
        {
            await using var factory = new LearningApiFactory();
            JwtBearerOptions options = factory.Services
                .GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
                .Get(JwtBearerDefaults.AuthenticationScheme);

            options.TokenValidationParameters.ClockSkew.ShouldBe(AuthRules.ClockSkew);
            options.MapInboundClaims.ShouldBeFalse();
            options.RequireHttpsMetadata.ShouldBeFalse();
            options.Audience.ShouldBe(AuthRules.Audience);
        }

        private static bool HasAnonymous(RouteEndpoint route)
        {
            foreach (object metadata in route.Metadata)
            {
                if (metadata is IAllowAnonymous)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasPolicy(RouteEndpoint route)
        {
            foreach (object metadata in route.Metadata)
            {
                if (metadata is IAuthorizeData authorize && !string.IsNullOrWhiteSpace(authorize.Policy))
                {
                    return true;
                }
            }

            return false;
        }

        private static HttpRequestMessage Get(string path, string role, string subject)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", JwksStub.Shared.Issue(role, subject));
            return request;
        }

        private static HttpRequestMessage Post(string path, string json, string role, string subject)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, path);
            request.Headers.TryAddWithoutValidation("Idempotency-Key", "auth-" + subject);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", JwksStub.Shared.Issue(role, subject));
            request.Content = Json(json);
            return request;
        }

        private static StringContent Json(string json)
        {
            return new StringContent(json, Encoding.UTF8, "application/json");
        }

        private static string CourseJson(string slug)
        {
            return "{\"slug\":\"" + slug + "\",\"technologySlug\":\"dotnet\",\"titlePl\":\"A\",\"titleEn\":\"B\",\"visibility\":\"public\"}";
        }

        private static string TypeOf(string body)
        {
            using JsonDocument document = JsonDocument.Parse(body);
            return document.RootElement.GetProperty("type").GetString() ?? "";
        }
    }
}