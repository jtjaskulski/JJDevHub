using JJDevHub.EventStore;
using JJDevHub.Shared.Kernel;

using Microsoft.Extensions.Time.Testing;

using News.Application;
using News.Application.Ports;
using News.Application.UseCases.Commands;
using News.Application.UseCases.Handlers;
using News.Domain;
using News.Tests;

using Shouldly;

namespace News.Application.Tests
{
    public sealed class ArticleWriteTests
    {
        private const string Token = "secret-token";

        [Fact]
        public async Task Revise_with_stale_version_returns_conflict()
        {
            Harness harness = Harness.Open();
            Result<int> created = await harness.Create.HandleAsync(Sample.Create(), CancellationToken.None);

            Result<int> revised = await harness.Revise.HandleAsync(Sample.Revise(0), CancellationToken.None);

            created.IsSuccess.ShouldBeTrue();
            revised.IsSuccess.ShouldBeFalse();
            revised.Error.Code.ShouldBe("stream.version.conflict");
            harness.Store.Count(harness.StreamId).ShouldBe(1);
        }

        [Fact]
        public async Task Create_enqueues_contract_name_without_clr_type()
        {
            Harness harness = Harness.Open();

            Result<int> created = await harness.Create.HandleAsync(Sample.Create(), CancellationToken.None);

            created.IsSuccess.ShouldBeTrue();
            OutboxMessage message = harness.Store.Messages.Single();
            message.Type.ShouldBe("news.article-created.v1");
            message.Payload.ShouldNotContain("ArticleCreated");
            message.Payload.ShouldNotContain("News.Domain");
        }

        [Fact]
        public async Task Create_stores_the_same_occurred_at_on_the_stream_and_the_outbox()
        {
            Harness harness = Harness.Open();

            await harness.Create.HandleAsync(Sample.Create(), CancellationToken.None);

            StreamEvent? stored = harness.Store.Last(harness.StreamId);
            stored.ShouldNotBeNull();
            harness.Store.Messages.Single().Payload.ShouldBe(System.Text.Encoding.UTF8.GetString(stored.Payload.Span));
            harness.Store.Messages.Single().OccurredAt.ShouldBe(stored.OccurredAt);
        }

        [Fact]
        public async Task Revise_blank_title_does_not_append()
        {
            Harness harness = Harness.Open();
            await harness.Create.HandleAsync(Sample.Create(), CancellationToken.None);

            Result<int> revised = await harness.Revise.HandleAsync(
                Sample.Revise(1, " ", "Title"),
                CancellationToken.None);

            revised.IsSuccess.ShouldBeFalse();
            revised.Error.Code.ShouldBe("news.text.blank");
            harness.Store.Count(harness.StreamId).ShouldBe(1);
        }

        [Fact]
        public async Task Second_publish_does_not_append_or_enqueue()
        {
            Harness harness = Harness.Open();
            Result<int> created = await harness.Create.HandleAsync(Sample.Create(), CancellationToken.None);
            Result<int> first = await harness.Publish.HandleAsync(new PublishArticleCommand("notatka", created.Value), CancellationToken.None);
            int events = harness.Store.Count(harness.StreamId);
            int messages = harness.Store.Messages.Count;

            Result<int> second = await harness.Publish.HandleAsync(new PublishArticleCommand("notatka", first.Value), CancellationToken.None);

            second.IsSuccess.ShouldBeTrue();
            second.Value.ShouldBe(first.Value);
            harness.Store.Count(harness.StreamId).ShouldBe(events);
            harness.Store.Messages.Count.ShouldBe(messages);
        }

        [Fact]
        public async Task Failed_commit_discards_stream_and_outbox()
        {
            Harness harness = Harness.Open();
            harness.Store.FailCommit = true;

            await Should.ThrowAsync<InvalidOperationException>(() => harness.Create.HandleAsync(Sample.Create(), CancellationToken.None));

            harness.Store.TotalEvents.ShouldBe(0);
            harness.Store.Messages.Count.ShouldBe(0);
        }

        [Fact]
        public async Task Revise_missing_article_returns_not_found()
        {
            Harness harness = Harness.Open();

            Result<int> revised = await harness.Revise.HandleAsync(Sample.Revise(1), CancellationToken.None);

            revised.IsSuccess.ShouldBeFalse();
            revised.Error.Code.ShouldBe("news.article.missing");
        }

        [Fact]
        public async Task Student_cannot_create()
        {
            Harness harness = Harness.Open(owner: false);

            Result<int> created = await harness.Create.HandleAsync(Sample.Create(), CancellationToken.None);

            created.IsSuccess.ShouldBeFalse();
            created.Error.Code.ShouldBe("news.owner.required");
            harness.Store.Messages.Count.ShouldBe(0);
        }

        [Fact]
        public async Task Create_audit_after_has_title_and_visibility()
        {
            Harness harness = Harness.Open();

            await harness.Create.HandleAsync(Sample.Create(), CancellationToken.None);

            string? after = harness.Store.Audits.Single().After;
            after.ShouldNotBeNull();
            after.ShouldContain("titlePl");
            after.ShouldContain("Title");
            after.ShouldContain("public");
            after.ShouldNotContain(Token);
        }

        [Fact]
        public async Task Second_create_with_the_same_slug_conflicts()
        {
            Harness harness = Harness.Open();
            await harness.Create.HandleAsync(Sample.Create(), CancellationToken.None);

            Result<int> again = await harness.Create.HandleAsync(Sample.Create(), CancellationToken.None);

            again.IsSuccess.ShouldBeFalse();
            again.Error.Code.ShouldBe("news.slug.taken");
            harness.Store.Messages.Count.ShouldBe(1);
        }

        [Fact]
        public void Replay_from_contract_json_matches_methods()
        {
            var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 11, 12, 0, 0, TimeSpan.Zero));
            Result<Slug> slug = Slug.Create("notatka");
            Result<LocalizedText> title = LocalizedText.Create("Tytuł", "Title");
            Result<LocalizedText> body = LocalizedText.Create("# Tresc", "# Body");
            Result<Article> created = Article.Create(slug.Value, title.Value, body.Value, Visibility.Private, clock);
            created.Value.Publish(clock);
            var history = new List<StreamEvent>();
            int version = 1;
            foreach (IDomainEvent domainEvent in created.Value.UncommittedEvents)
            {
                NewEvent stored = ArticleEvents.ToStored(domainEvent, "notatka");
                history.Add(new StreamEvent(stored.Type, version, stored.Payload, stored.OccurredAt));
                version++;
            }

            Article replayed = Article.Blank(created.Value.Id);
            Result replay = ArticleEvents.Replay(replayed, history);

            replay.IsSuccess.ShouldBeTrue();
            replayed.Title.Polish.ShouldBe("Tytuł");
            replayed.Visibility.ShouldBe(Visibility.Private);
            replayed.IsPublished.ShouldBeTrue();
        }

        private static class Sample
        {
            public static CreateArticleCommand Create()
            {
                return new CreateArticleCommand("notatka", "Tytuł", "Title", "# Tresc", "# Body", "public");
            }

            public static ReviseArticleCommand Revise(int version, string titlePl = "Inny", string titleEn = "Other")
            {
                return new ReviseArticleCommand("notatka", version, titlePl, titleEn, "# Tresc", "# Body", "students");
            }
        }

        private sealed class Harness
        {
            private Harness(bool owner)
            {
                Store = new MemoryArticleStore();
                var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 11, 12, 0, 0, TimeSpan.Zero));
                var actor = new Actor(owner);
                var recorder = new ArticleRecorder(Store, Store, Store, Store, Store, new FixedCorrelationId());
                Create = new CreateArticleHandler(recorder, clock, actor);
                Revise = new ReviseArticleHandler(recorder, clock, actor);
                Publish = new PublishArticleHandler(recorder, clock, actor);
            }

            public MemoryArticleStore Store { get; }

            public CreateArticleHandler Create { get; }

            public ReviseArticleHandler Revise { get; }

            public PublishArticleHandler Publish { get; }

            public string StreamId => Store.Messages.Count == 0
                ? ""
                : ArticleStreams.Format(Store.Audits[0].EntityId);

            public static Harness Open(bool owner = true)
            {
                return new Harness(owner);
            }
        }

        private sealed class Actor(bool owner) : ICurrentActor
        {
            public string Name => owner ? "owner" : "";

            public bool IsOwner => owner;

            public bool IsStudent => !owner;
        }
    }
}