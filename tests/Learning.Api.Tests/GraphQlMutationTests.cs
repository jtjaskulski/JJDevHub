using System.Net;

using JJDevHub.Auth;

using Shouldly;

namespace Learning.Api.Tests
{
    public sealed class GraphQlMutationTests
    {
        [Fact]
        public async Task Blank_title_returns_learning_title_blank()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            factory.AllowTechnology("dotnet");
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                GraphQlHttp.Post(Publish("   ", "blank-1"), AuthRules.Owner),
                cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK, body);
            GraphQlHttp.ErrorCode(body).ShouldBe("learning.title.blank");
            GraphQlHttp.PublishedId(body).ShouldBeNull();
        }

        [Fact]
        public async Task Missing_idempotency_key_is_rejected()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                GraphQlHttp.Post(Publish("Podstawy", null), AuthRules.Owner),
                cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            GraphQlHttp.ErrorCode(body).ShouldBe("learning.idempotency.required");
            GraphQlHttp.PublishedId(body).ShouldBeNull();
        }

        [Fact]
        public async Task Blank_idempotency_key_is_rejected()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                GraphQlHttp.Post(Publish("Podstawy", "   "), AuthRules.Owner),
                cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            GraphQlHttp.ErrorCode(body).ShouldBe("learning.idempotency.required");
        }

        [Fact]
        public async Task Long_idempotency_key_is_rejected()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                GraphQlHttp.Post(Publish("Podstawy", new string('k', 201)), AuthRules.Owner),
                cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            GraphQlHttp.ErrorCode(body).ShouldBe("learning.idempotency.required");
        }

        [Fact]
        public async Task Anonymous_publish_does_not_create_a_course()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            factory.AllowTechnology("dotnet");
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                GraphQlHttp.Post(Publish("Podstawy", "anon-1")),
                cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            GraphQlHttp.PublishedId(body).ShouldBeNull();
            GraphQlHttp.ErrorCode(body).ShouldNotBeNull();
        }

        [Fact]
        public async Task Same_key_returns_the_same_id()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            factory.AllowTechnology("dotnet");
            using HttpClient client = factory.CreateClient();
            string query = Publish("Podstawy", "same-1");

            using HttpResponseMessage first = await client.SendAsync(
                GraphQlHttp.Post(query, AuthRules.Owner),
                cancellationToken);
            string firstBody = await first.Content.ReadAsStringAsync(cancellationToken);
            using HttpResponseMessage second = await client.SendAsync(
                GraphQlHttp.Post(query, AuthRules.Owner),
                cancellationToken);
            string secondBody = await second.Content.ReadAsStringAsync(cancellationToken);

            string? id = GraphQlHttp.PublishedId(firstBody);
            id.ShouldNotBeNull();
            GraphQlHttp.PublishedId(secondBody).ShouldBe(id);
            secondBody.ShouldNotContain("learning.slug.taken");
        }

        [Fact]
        public async Task Same_key_different_title_returns_mismatch()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            factory.AllowTechnology("dotnet");
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage first = await client.SendAsync(
                GraphQlHttp.Post(Publish("Podstawy", "mix-1"), AuthRules.Owner),
                cancellationToken);
            using HttpResponseMessage second = await client.SendAsync(
                GraphQlHttp.Post(Publish("Inny", "mix-1"), AuthRules.Owner),
                cancellationToken);
            string secondBody = await second.Content.ReadAsStringAsync(cancellationToken);

            first.StatusCode.ShouldBe(HttpStatusCode.OK);
            GraphQlHttp.ErrorCode(secondBody).ShouldBe("learning.idempotency.mismatch");
        }

        private static string Publish(string titlePl, string? key)
        {
            string keyArgument = "";
            if (key is not null)
            {
                keyArgument = ", idempotencyKey: \"" + key + "\"";
            }

            return "mutation { publishCourse(slug: \"kurs-gql\", technologySlug: \"dotnet\", titlePl: \""
                + titlePl
                + "\", titleEn: \"Basics\", visibility: \"public\""
                + keyArgument
                + ") { id } }";
        }
    }
}