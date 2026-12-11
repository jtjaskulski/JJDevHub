using System.Text;
using System.Text.Json.Nodes;

using JJDevHub.EventStore;
using JJDevHub.Shared.Kernel;

using Shouldly;

namespace JJDevHub.EventStore.Tests
{
    internal static class EventStoreContract
    {
        private const string TypeName = "news.article-created.v1";

        private static readonly DateTimeOffset At = new(2026, 12, 11, 2, 0, 0, TimeSpan.Zero);

        public static async Task SecondAppendWithSameExpectedVersionConflicts(
            IEventStore store,
            CancellationToken cancellationToken)
        {
            StreamKey key = ArticleKey();
            Result first = await store.Append(key, 0, Batch("{\"n\":1}", "{\"n\":2}"), cancellationToken);
            Result second = await store.Append(key, 0, Batch("{\"n\":3}", "{\"n\":4}"), cancellationToken);

            first.IsSuccess.ShouldBeTrue();
            second.IsSuccess.ShouldBeFalse();
            second.Error.Kind.ShouldBe(ResultErrorKind.Conflict);
            second.Error.Code.ShouldBe("stream.version.conflict");
            Result<IReadOnlyList<StreamEvent>> read = await store.Read(key, cancellationToken);
            read.IsSuccess.ShouldBeTrue();
            read.Value.Count.ShouldBe(2);
            JsonEquals(read.Value[0].Payload, "{\"n\":1}");
            JsonEquals(read.Value[1].Payload, "{\"n\":2}");
        }

        public static async Task AppendEmptyListReturnsStreamEventsEmpty(
            IEventStore store,
            CancellationToken cancellationToken)
        {
            StreamKey key = ArticleKey();
            Result empty = await store.Append(key, 0, [], cancellationToken);
            Result created = await store.Append(key, 0, Batch("{\"n\":1}"), cancellationToken);

            empty.IsSuccess.ShouldBeFalse();
            empty.Error.Kind.ShouldBe(ResultErrorKind.Invalid);
            empty.Error.Code.ShouldBe("stream.events.empty");
            created.IsSuccess.ShouldBeTrue();
            Result<IReadOnlyList<StreamEvent>> read = await store.Read(key, cancellationToken);
            read.IsSuccess.ShouldBeTrue();
            read.Value.Count.ShouldBe(1);
            read.Value[0].Version.ShouldBe(1);
        }

        public static async Task AppendBlankStreamKeyReturnsStreamKeyBlank(
            IEventStore store,
            CancellationToken cancellationToken)
        {
            Result<StreamKey> missing = StreamKey.Create(null);
            Result<StreamKey> empty = StreamKey.Create("");
            Result<StreamKey> whitespace = StreamKey.Create(" ");
            Result appended = await store.Append(default, 0, Batch("{\"n\":1}"), cancellationToken);
            Result<IReadOnlyList<StreamEvent>> read = await store.Read(default, cancellationToken);

            missing.IsSuccess.ShouldBeFalse();
            missing.Error.Kind.ShouldBe(ResultErrorKind.Invalid);
            missing.Error.Code.ShouldBe("stream.key.blank");
            empty.IsSuccess.ShouldBeFalse();
            empty.Error.Code.ShouldBe("stream.key.blank");
            whitespace.IsSuccess.ShouldBeFalse();
            whitespace.Error.Code.ShouldBe("stream.key.blank");
            appended.IsSuccess.ShouldBeFalse();
            appended.Error.Kind.ShouldBe(ResultErrorKind.Invalid);
            appended.Error.Code.ShouldBe("stream.key.blank");
            read.IsSuccess.ShouldBeFalse();
            read.Error.Code.ShouldBe("stream.key.blank");
        }

        public static async Task SecondAppendWithCurrentVersionAddsNext(
            IEventStore store,
            CancellationToken cancellationToken)
        {
            StreamKey key = ArticleKey();
            Result first = await store.Append(key, 0, Batch("{\"n\":1}", "{\"n\":2}"), cancellationToken);
            Result next = await store.Append(key, 2, Batch("{\"n\":3}"), cancellationToken);

            first.IsSuccess.ShouldBeTrue();
            next.IsSuccess.ShouldBeTrue();
            Result<IReadOnlyList<StreamEvent>> read = await store.Read(key, cancellationToken);
            read.IsSuccess.ShouldBeTrue();
            read.Value.Count.ShouldBe(3);
            read.Value[2].Version.ShouldBe(3);
        }

        public static async Task ReadReturnsEventsInVersionOrder(
            IEventStore store,
            CancellationToken cancellationToken)
        {
            StreamKey key = ArticleKey();
            Result appended = await store.Append(key, 0, Batch("{\"n\":1}", "{\"n\":2}"), cancellationToken);

            appended.IsSuccess.ShouldBeTrue();
            Result<IReadOnlyList<StreamEvent>> read = await store.Read(key, cancellationToken);
            read.IsSuccess.ShouldBeTrue();
            read.Value.Count.ShouldBe(2);
            read.Value[0].Version.ShouldBe(1);
            read.Value[1].Version.ShouldBe(2);
            read.Value[0].Type.ShouldBe(TypeName);
            read.Value[1].Type.ShouldBe(TypeName);
            read.Value[0].Type.ShouldNotBe("ArticleCreated");
            JsonEquals(read.Value[0].Payload, "{\"n\":1}");
            JsonEquals(read.Value[1].Payload, "{\"n\":2}");
            read.Value[0].OccurredAt.ShouldBe(At);
            read.Value[1].OccurredAt.ShouldBe(At);
        }

        public static async Task ReadMissingStreamReturnsEmpty(
            IEventStore store,
            CancellationToken cancellationToken)
        {
            Result<IReadOnlyList<StreamEvent>> read = await store.Read(ArticleKey(), cancellationToken);

            read.IsSuccess.ShouldBeTrue();
            read.Value.Count.ShouldBe(0);
        }

        public static void ReadEventHasNoPositionAndStoredEventHas()
        {
            typeof(StreamEvent).GetProperty("Position").ShouldBeNull();
            typeof(StoredEvent).GetProperty("Position").ShouldNotBeNull();
        }

        public static async Task TwoStreamsKeepOwnVersionsAndSharePosition(
            IEventStore store,
            CancellationToken cancellationToken)
        {
            StreamKey article = ArticleKey();
            StreamKey profile = ProfileKey();
            Result first = await store.Append(article, 0, Batch("{\"n\":1}"), cancellationToken);
            Result second = await store.Append(profile, 0, Batch("{\"n\":2}"), cancellationToken);

            first.IsSuccess.ShouldBeTrue();
            second.IsSuccess.ShouldBeTrue();
            Result<IReadOnlyList<StreamEvent>> articleEvents = await store.Read(article, cancellationToken);
            Result<IReadOnlyList<StreamEvent>> profileEvents = await store.Read(profile, cancellationToken);
            articleEvents.Value.Single().Version.ShouldBe(1);
            profileEvents.Value.Single().Version.ShouldBe(1);
            Result<IReadOnlyList<StoredEvent>> all = await store.ReadAfter(0, cancellationToken);
            all.IsSuccess.ShouldBeTrue();
            StoredEvent articleStored = all.Value.Single(item => item.StreamId == article.Value);
            StoredEvent profileStored = all.Value.Single(item => item.StreamId == profile.Value);
            articleStored.Version.ShouldBe(1);
            profileStored.Version.ShouldBe(1);
            articleStored.Position.ShouldBeLessThan(profileStored.Position);
        }

        public static async Task ReadAfterCursorSkipsEarlierPosition(
            IEventStore store,
            CancellationToken cancellationToken)
        {
            StreamKey key = ArticleKey();
            Result appended = await store.Append(key, 0, Batch("{\"n\":1}", "{\"n\":2}"), cancellationToken);

            appended.IsSuccess.ShouldBeTrue();
            Result<IReadOnlyList<StoredEvent>> all = await store.ReadAfter(0, cancellationToken);
            StoredEvent[] mine = all.Value.Where(item => item.StreamId == key.Value).OrderBy(item => item.Position).ToArray();
            mine.Length.ShouldBe(2);
            Result<IReadOnlyList<StoredEvent>> later = await store.ReadAfter(mine[0].Position, cancellationToken);
            later.IsSuccess.ShouldBeTrue();
            later.Value.Any(item => item.StreamId == key.Value && item.Version == 1).ShouldBeFalse();
            later.Value.Any(item => item.StreamId == key.Value && item.Version == 2).ShouldBeTrue();
        }

        public static async Task ConcurrentAppendsWithSameExpectedVersionKeepOneBatch(
            IEventStore store,
            CancellationToken cancellationToken)
        {
            StreamKey key = ArticleKey();
            Task<Result> left = store.Append(key, 0, Batch("{\"n\":1}", "{\"n\":2}"), cancellationToken);
            Task<Result> right = store.Append(key, 0, Batch("{\"n\":3}", "{\"n\":4}"), cancellationToken);
            Result[] results = await Task.WhenAll(left, right);

            int successes = 0;
            int conflicts = 0;
            foreach (Result result in results)
            {
                if (result.IsSuccess)
                {
                    successes++;
                    continue;
                }

                result.Error.Kind.ShouldBe(ResultErrorKind.Conflict);
                result.Error.Code.ShouldBe("stream.version.conflict");
                conflicts++;
            }

            successes.ShouldBe(1);
            conflicts.ShouldBe(1);
            Result<IReadOnlyList<StreamEvent>> read = await store.Read(key, cancellationToken);
            read.IsSuccess.ShouldBeTrue();
            read.Value.Count.ShouldBe(2);
        }

        public static StreamKey ArticleKey()
        {
            return Key("article");
        }

        public static NewEvent Created(string json)
        {
            return new NewEvent(TypeName, Encoding.UTF8.GetBytes(json), At);
        }

        private static StreamKey ProfileKey()
        {
            return Key("profile");
        }

        private static StreamKey Key(string prefix)
        {
            Result<StreamKey> key = StreamKey.Create($"{prefix}/{Guid.CreateVersion7()}");
            key.IsSuccess.ShouldBeTrue();
            return key.Value;
        }

        private static NewEvent[] Batch(params string[] payloads)
        {
            var events = new NewEvent[payloads.Length];
            for (int index = 0; index < payloads.Length; index++)
            {
                events[index] = Created(payloads[index]);
            }

            return events;
        }

        private static void JsonEquals(ReadOnlyMemory<byte> payload, string expected)
        {
            JsonNode? actual = JsonNode.Parse(Encoding.UTF8.GetString(payload.Span));
            JsonNode? wanted = JsonNode.Parse(expected);
            JsonNode.DeepEquals(actual, wanted).ShouldBeTrue();
        }
    }
}