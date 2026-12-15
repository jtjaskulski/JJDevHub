using System.Net;
using System.Text.Json;

using JJDevHub.Auth;
using JJDevHub.EventStore;

using Microsoft.Extensions.DependencyInjection;

using Shouldly;

namespace Cv.Api.Tests
{
    public sealed class PublicCvTests(CvPagePostgres postgres) : IClassFixture<CvPagePostgres>
    {
        [Fact]
        [Trait("Category", "Integration")]
        public async Task Missing_technology_copy_does_not_fail_the_page()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await postgres.ClearAsync(cancellationToken);
            await postgres.InsertSectionAsync(
                "profile",
                Guid.CreateVersion7(),
                CvPageClient.Json(new { headlinePl = "Jakub", headlineEn = "Jakub" }),
                false,
                false,
                3,
                cancellationToken);
            await postgres.InsertSectionAsync(
                "position",
                Guid.CreateVersion7(),
                CvPageClient.Json(new { textPl = "Firma", textEn = "Company" }),
                false,
                false,
                2,
                cancellationToken);
            await postgres.InsertSectionAsync(
                "skill",
                Guid.CreateVersion7(),
                CvPageClient.Json(new { technologySlug = "dotnet", level = "daily" }),
                false,
                false,
                1,
                cancellationToken);
            using HttpClient client = postgres.CreateClient();

            using HttpResponseMessage response = await CvPageClient.GetAsync(client, "/", null, cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            postgres.Services.GetService<IEventStore>().ShouldBeNull();
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            response.Headers.ETag.ShouldBeNull();
            body.ShouldNotContain("Host=");
            body.ShouldNotContain("Password=");
            using JsonDocument document = JsonDocument.Parse(body);
            document.RootElement.TryGetProperty("version", out _).ShouldBeFalse();
            document.RootElement.TryGetProperty("hidden", out _).ShouldBeFalse();
            document.RootElement.GetProperty("profile").GetProperty("headlinePl").GetString().ShouldBe("Jakub");
            document.RootElement.GetProperty("profile").GetProperty("version").GetInt32().ShouldBe(3);
            document.RootElement.GetProperty("positions")[0].GetProperty("textPl").GetString().ShouldBe("Firma");
            JsonElement skill = document.RootElement.GetProperty("skills")[0];
            skill.GetProperty("technologySlug").GetString().ShouldBe("dotnet");
            skill.GetProperty("namePl").GetString().ShouldBe("");
            skill.GetProperty("nameEn").GetString().ShouldBe("");
            skill.GetProperty("catalogMissing").GetBoolean().ShouldBeTrue();
            skill.GetProperty("version").GetInt32().ShouldBe(1);
            skill.TryGetProperty("hidden", out _).ShouldBeFalse();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Deleted_technology_copy_marks_catalog_missing_and_keeps_the_page()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await postgres.ClearAsync(cancellationToken);
            await postgres.InsertCopyAsync("dotnet", "Dotnet", "Dotnet", true, 4, cancellationToken);
            await postgres.InsertCopyAsync("kafka", "Kafka", "Kafka", false, 2, cancellationToken);
            await postgres.InsertSectionAsync(
                "skill",
                Guid.CreateVersion7(),
                CvPageClient.Json(new { technologySlug = "dotnet", level = "daily" }),
                false,
                false,
                1,
                cancellationToken);
            await postgres.InsertSectionAsync(
                "skill",
                Guid.CreateVersion7(),
                CvPageClient.Json(new { technologySlug = "kafka", level = "used" }),
                false,
                false,
                1,
                cancellationToken);
            using HttpClient client = postgres.CreateClient();

            using HttpResponseMessage response = await CvPageClient.GetAsync(client, "/", null, cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            using JsonDocument document = JsonDocument.Parse(body);
            JsonElement dotnet = Find(document.RootElement.GetProperty("skills"), "dotnet");
            JsonElement kafka = Find(document.RootElement.GetProperty("skills"), "kafka");
            dotnet.GetProperty("catalogMissing").GetBoolean().ShouldBeTrue();
            dotnet.GetProperty("namePl").GetString().ShouldBe("Dotnet");
            dotnet.GetProperty("nameEn").GetString().ShouldBe("Dotnet");
            kafka.GetProperty("catalogMissing").GetBoolean().ShouldBeFalse();
            kafka.GetProperty("namePl").GetString().ShouldBe("Kafka");
            kafka.GetProperty("nameEn").GetString().ShouldBe("Kafka");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Hidden_section_is_absent_publicly_and_present_for_owner()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await postgres.ClearAsync(cancellationToken);
            await postgres.InsertSectionAsync(
                "position",
                Guid.CreateVersion7(),
                CvPageClient.Json(new { textPl = "Widoczne", textEn = "Visible" }),
                false,
                false,
                1,
                cancellationToken);
            await postgres.InsertSectionAsync(
                "position",
                Guid.CreateVersion7(),
                CvPageClient.Json(new { textPl = "Sekret", textEn = "Secret" }),
                true,
                false,
                4,
                cancellationToken);
            using HttpClient client = postgres.CreateClient();

            using HttpResponseMessage response = await CvPageClient.GetAsync(client, "/", null, cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);
            using HttpResponseMessage managed = await CvPageClient.GetAsync(client, "/manage", AuthRules.Owner, cancellationToken);
            string managedBody = await managed.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            response.Headers.ETag.ShouldBeNull();
            using JsonDocument document = JsonDocument.Parse(body);
            document.RootElement.GetProperty("positions").GetArrayLength().ShouldBe(1);
            document.RootElement.GetProperty("positions")[0].GetProperty("textPl").GetString().ShouldBe("Widoczne");
            document.RootElement.GetProperty("positions")[0].TryGetProperty("hidden", out _).ShouldBeFalse();
            body.Contains("Sekret", StringComparison.Ordinal).ShouldBeFalse();
            managed.StatusCode.ShouldBe(HttpStatusCode.OK);
            managed.Headers.ETag.ShouldBeNull();
            using JsonDocument owner = JsonDocument.Parse(managedBody);
            owner.RootElement.TryGetProperty("version", out _).ShouldBeFalse();
            owner.RootElement.GetProperty("positions").GetArrayLength().ShouldBe(2);
            JsonElement secret = FindText(owner.RootElement.GetProperty("positions"), "Sekret");
            secret.GetProperty("hidden").GetBoolean().ShouldBeTrue();
            secret.GetProperty("version").GetInt32().ShouldBe(4);
            FindText(owner.RootElement.GetProperty("positions"), "Widoczne").GetProperty("hidden").GetBoolean().ShouldBeFalse();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Hidden_profile_drops_out_of_the_public_document()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await postgres.ClearAsync(cancellationToken);
            await postgres.InsertSectionAsync(
                "profile",
                Guid.CreateVersion7(),
                CvPageClient.Json(new { headlinePl = "Cicho", headlineEn = "Quiet" }),
                true,
                false,
                2,
                cancellationToken);
            using HttpClient client = postgres.CreateClient();

            using HttpResponseMessage response = await CvPageClient.GetAsync(client, "/", null, cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);
            using HttpResponseMessage managed = await CvPageClient.GetAsync(client, "/manage", AuthRules.Owner, cancellationToken);
            string managedBody = await managed.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            using JsonDocument document = JsonDocument.Parse(body);
            document.RootElement.GetProperty("profile").ValueKind.ShouldBe(JsonValueKind.Null);
            using JsonDocument owner = JsonDocument.Parse(managedBody);
            owner.RootElement.GetProperty("profile").GetProperty("headlinePl").GetString().ShouldBe("Cicho");
            owner.RootElement.GetProperty("profile").GetProperty("hidden").GetBoolean().ShouldBeTrue();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Position_text_is_not_html()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            string text = "Linia\n# Tytul\n<script>alert(1)</script>";
            await postgres.ClearAsync(cancellationToken);
            await postgres.InsertSectionAsync(
                "position",
                Guid.CreateVersion7(),
                CvPageClient.Json(new { textPl = text, textEn = "Line" }),
                false,
                false,
                1,
                cancellationToken);
            using HttpClient client = postgres.CreateClient();

            using HttpResponseMessage response = await CvPageClient.GetAsync(client, "/", null, cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            using JsonDocument document = JsonDocument.Parse(body);
            JsonElement position = document.RootElement.GetProperty("positions")[0];
            position.GetProperty("textPl").GetString().ShouldBe(text);
            position.TryGetProperty("html", out _).ShouldBeFalse();
            body.Contains("<h1", StringComparison.Ordinal).ShouldBeFalse();
            body.Contains("<p>", StringComparison.Ordinal).ShouldBeFalse();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Empty_cv_is_ok()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await postgres.ClearAsync(cancellationToken);
            using HttpClient client = postgres.CreateClient();

            using HttpResponseMessage response = await CvPageClient.GetAsync(client, "/", null, cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            response.Headers.ETag.ShouldBeNull();
            using JsonDocument document = JsonDocument.Parse(body);
            document.RootElement.GetProperty("profile").ValueKind.ShouldBe(JsonValueKind.Null);
            document.RootElement.GetProperty("positions").GetArrayLength().ShouldBe(0);
            document.RootElement.GetProperty("projects").GetArrayLength().ShouldBe(0);
            document.RootElement.GetProperty("educations").GetArrayLength().ShouldBe(0);
            document.RootElement.GetProperty("activities").GetArrayLength().ShouldBe(0);
            document.RootElement.GetProperty("languages").GetArrayLength().ShouldBe(0);
            document.RootElement.GetProperty("skills").GetArrayLength().ShouldBe(0);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Removed_skill_is_absent()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await postgres.ClearAsync(cancellationToken);
            await postgres.InsertSectionAsync(
                "skill",
                Guid.CreateVersion7(),
                CvPageClient.Json(new { technologySlug = "dotnet", level = "daily" }),
                false,
                true,
                2,
                cancellationToken);
            using HttpClient client = postgres.CreateClient();

            using HttpResponseMessage response = await CvPageClient.GetAsync(client, "/", null, cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);
            using HttpResponseMessage managed = await CvPageClient.GetAsync(client, "/manage", AuthRules.Owner, cancellationToken);
            string managedBody = await managed.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            using JsonDocument document = JsonDocument.Parse(body);
            document.RootElement.GetProperty("skills").GetArrayLength().ShouldBe(0);
            using JsonDocument owner = JsonDocument.Parse(managedBody);
            owner.RootElement.GetProperty("skills").GetArrayLength().ShouldBe(0);
        }

        private static JsonElement Find(JsonElement skills, string slug)
        {
            foreach (JsonElement skill in skills.EnumerateArray())
            {
                if (skill.GetProperty("technologySlug").GetString() == slug)
                {
                    return skill;
                }
            }

            throw new InvalidOperationException("Brak skillu " + slug + ".");
        }

        private static JsonElement FindText(JsonElement sections, string text)
        {
            foreach (JsonElement section in sections.EnumerateArray())
            {
                if (section.GetProperty("textPl").GetString() == text)
                {
                    return section;
                }
            }

            throw new InvalidOperationException("Brak sekcji.");
        }
    }
}