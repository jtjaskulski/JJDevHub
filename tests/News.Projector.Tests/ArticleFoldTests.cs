using JJDevHub.Shared.Kernel;

using News.Contracts;
using News.Infrastructure.Read;

using Shouldly;

namespace News.Projector.Tests
{
    public sealed class ArticleFoldTests
    {
        [Fact]
        public void Created_then_published_stores_markdown_and_stream_version_without_html()
        {
            var occurredAt = new DateTimeOffset(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);
            var created = new ArticleCreatedV1("notatka", "Tytuł", "Title", "# Markdown", "# Body", "public", occurredAt);
            Result<ArticleState> started = ArticleFold.Apply(
                null,
                "notatka",
                EventName.For<ArticleCreatedV1>(),
                ContractJson.Serialize(created),
                1);
            var published = new ArticlePublishedV1("notatka", occurredAt);
            Result<ArticleState> folded = ArticleFold.Apply(
                started.Value,
                "notatka",
                EventName.For<ArticlePublishedV1>(),
                ContractJson.Serialize(published),
                4);

            string payload = ArticleFold.Serialize(folded.Value);

            folded.IsSuccess.ShouldBeTrue();
            folded.Value.Version.ShouldBe(4);
            folded.Value.IsPublished.ShouldBeTrue();
            payload.ShouldContain("# Markdown");
            payload.ShouldNotContain("html");
        }
    }
}