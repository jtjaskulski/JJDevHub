using System.Reflection;

using JJDevHub.Shared.Kernel;

using Microsoft.Extensions.Time.Testing;

using News.Domain;

using Shouldly;

namespace News.Domain.Tests
{
    public sealed class ArticleTests
    {
        private static readonly DateTimeOffset At = new(2026, 12, 11, 2, 0, 0, TimeSpan.Zero);

        [Fact]
        public void Replay_matches_state_built_by_methods()
        {
            Article source = Published();

            Article replayed = Article.Blank(source.Id);
            replayed.Replay(source.UncommittedEvents);

            replayed.Id.ShouldBe(source.Id);
            replayed.Title.Polish.ShouldBe("Nowa");
            replayed.Title.English.ShouldBe("New");
            replayed.Body.Polish.ShouldBe("# B");
            replayed.Body.English.ShouldBe("# B en");
            replayed.Visibility.ShouldBe(Visibility.Private);
            replayed.Slug.Value.ShouldBe("notatka");
            replayed.IsPublished.ShouldBeTrue();
            replayed.PublishedAt.ShouldBe(At);
            replayed.Version.ShouldBe(source.Version);
            replayed.Version.ShouldBe(3);
            replayed.UncommittedEvents.Count.ShouldBe(0);
        }

        [Fact]
        public void Create_blank_title_returns_invalid()
        {
            Result<Article> created = Article.Create(
                SlugOf("notatka"),
                LocalizedText.Empty,
                LocalizedText.Empty,
                Visibility.Students,
                Clock());

            created.IsSuccess.ShouldBeFalse();
            created.Error.Kind.ShouldBe(ResultErrorKind.Invalid);
            created.Error.Code.ShouldBe("news.title.blank");
        }

        [Fact]
        public void Publish_again_does_not_append_event()
        {
            Article article = Published();
            int version = article.Version;
            int count = article.UncommittedEvents.Count;
            DateTimeOffset? publishedAt = article.PublishedAt;

            Result again = article.Publish(Clock());

            again.IsSuccess.ShouldBeTrue();
            article.IsPublished.ShouldBeTrue();
            article.PublishedAt.ShouldBe(publishedAt);
            article.Version.ShouldBe(version);
            article.UncommittedEvents.Count.ShouldBe(count);
        }

        [Fact]
        public void Revise_blank_title_does_not_append()
        {
            Article article = Created();

            Result revised = article.Revise(LocalizedText.Empty, TextOf("# B", "# B en"), Visibility.Private, Clock());

            revised.IsSuccess.ShouldBeFalse();
            revised.Error.Kind.ShouldBe(ResultErrorKind.Invalid);
            revised.Error.Code.ShouldBe("news.title.blank");
            article.Title.Polish.ShouldBe("Notatka");
            article.Version.ShouldBe(1);
            article.UncommittedEvents.Count.ShouldBe(1);
        }

        [Fact]
        public void Revise_on_copy_does_not_change_source()
        {
            Article source = Published();
            Article copy = Article.Blank(source.Id);
            copy.Replay(source.UncommittedEvents);

            Result revised = copy.Revise(TextOf("Inna", "Other"), TextOf("# C", "# C en"), Visibility.Public, Clock());

            revised.IsSuccess.ShouldBeTrue();
            source.Title.Polish.ShouldBe("Nowa");
            copy.Title.Polish.ShouldBe("Inna");
        }

        [Fact]
        public void Revise_after_replay_appends_only_the_new_fact()
        {
            Article source = Published();
            Article replayed = Article.Blank(source.Id);
            replayed.Replay(source.UncommittedEvents);
            replayed.Version.ShouldBe(3);
            replayed.UncommittedEvents.Count.ShouldBe(0);

            Result revised = replayed.Revise(TextOf("Inna", "Other"), TextOf("# C", "# C en"), Visibility.Public, Clock());

            revised.IsSuccess.ShouldBeTrue();
            replayed.Version.ShouldBe(4);
            replayed.UncommittedEvents.Count.ShouldBe(1);
            replayed.UncommittedEvents[0].ShouldBeOfType<ArticleRevised>();
            source.Version.ShouldBe(3);
            source.UncommittedEvents.Count.ShouldBe(3);
        }

        [Fact]
        public void Revise_after_publish_keeps_published()
        {
            Article article = Published();
            DateTimeOffset? publishedAt = article.PublishedAt;

            Result revised = article.Revise(TextOf("Nowa 2", "New 2"), TextOf("# D", "# D en"), Visibility.Students, Clock());

            revised.IsSuccess.ShouldBeTrue();
            article.IsPublished.ShouldBeTrue();
            article.PublishedAt.ShouldBe(publishedAt);
        }

        [Fact]
        public void Revise_keeps_slug()
        {
            Article article = Created();

            Result revised = article.Revise(TextOf("Nowa", "New"), TextOf("# B", "# B en"), Visibility.Private, Clock());

            revised.IsSuccess.ShouldBeTrue();
            article.Slug.Value.ShouldBe("notatka");
        }

        [Fact]
        public void Event_names_match_dictionary()
        {
            EventName.For<ArticleCreated>().ShouldBe("news.article-created.v1");
            EventName.SchemaVersion<ArticleCreated>().ShouldBe(1);
            EventName.For<ArticleRevised>().ShouldBe("news.article-revised.v1");
            EventName.SchemaVersion<ArticleRevised>().ShouldBe(1);
            EventName.For<ArticlePublished>().ShouldBe("news.article-published.v1");
            EventName.SchemaVersion<ArticlePublished>().ShouldBe(1);
        }

        [Fact]
        public void Create_slug_with_space_returns_invalid()
        {
            Result<Slug> slug = Slug.Create("notat ka");

            slug.IsSuccess.ShouldBeFalse();
            slug.Error.Kind.ShouldBe(ResultErrorKind.Invalid);
            slug.Error.Code.ShouldBe("news.slug.invalid");
        }

        [Fact]
        public void Domain_does_not_reference_ef_or_kafka()
        {
            AssemblyName[] referenced = typeof(Article).Assembly.GetReferencedAssemblies();

            foreach (AssemblyName name in referenced)
            {
                if (name.Name is null)
                {
                    continue;
                }

                name.Name.Contains("EntityFramework", StringComparison.Ordinal).ShouldBeFalse();
                name.Name.Contains("Kafka", StringComparison.Ordinal).ShouldBeFalse();
                name.Name.StartsWith("Learning", StringComparison.Ordinal).ShouldBeFalse();
            }
        }

        [Fact]
        public void Domain_does_not_reference_event_store()
        {
            AssemblyName[] referenced = typeof(Article).Assembly.GetReferencedAssemblies();

            foreach (AssemblyName name in referenced)
            {
                if (name.Name is null)
                {
                    continue;
                }

                name.Name.Contains("EventStore", StringComparison.Ordinal).ShouldBeFalse();
            }
        }

        private static Article Created()
        {
            Result<Article> created = Article.Create(
                SlugOf("notatka"),
                TextOf("Notatka", "Note"),
                TextOf("# A", "# A en"),
                Visibility.Students,
                Clock());
            created.IsSuccess.ShouldBeTrue();
            return created.Value;
        }

        private static Article Published()
        {
            Article article = Created();
            Result revised = article.Revise(TextOf("Nowa", "New"), TextOf("# B", "# B en"), Visibility.Private, Clock());
            revised.IsSuccess.ShouldBeTrue();
            Result published = article.Publish(Clock());
            published.IsSuccess.ShouldBeTrue();
            return article;
        }

        private static FakeTimeProvider Clock()
        {
            return new FakeTimeProvider(At);
        }

        private static Slug SlugOf(string value)
        {
            Result<Slug> slug = Slug.Create(value);
            slug.IsSuccess.ShouldBeTrue();
            return slug.Value;
        }

        private static LocalizedText TextOf(string? polish, string? english)
        {
            Result<LocalizedText> text = LocalizedText.Create(polish, english);
            text.IsSuccess.ShouldBeTrue();
            return text.Value;
        }
    }
}