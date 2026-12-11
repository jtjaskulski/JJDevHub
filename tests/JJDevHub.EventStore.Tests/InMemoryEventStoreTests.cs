using JJDevHub.EventStore;

namespace JJDevHub.EventStore.Tests
{
    public sealed class InMemoryEventStoreTests
    {
        [Fact]
        public Task Second_append_with_same_expected_version_conflicts()
        {
            return EventStoreContract.SecondAppendWithSameExpectedVersionConflicts(
                new InMemoryEventStore(),
                TestContext.Current.CancellationToken);
        }

        [Fact]
        public Task Append_empty_list_returns_stream_events_empty()
        {
            return EventStoreContract.AppendEmptyListReturnsStreamEventsEmpty(
                new InMemoryEventStore(),
                TestContext.Current.CancellationToken);
        }

        [Fact]
        public Task Append_blank_stream_key_returns_stream_key_blank()
        {
            return EventStoreContract.AppendBlankStreamKeyReturnsStreamKeyBlank(
                new InMemoryEventStore(),
                TestContext.Current.CancellationToken);
        }

        [Fact]
        public Task Second_append_with_current_version_adds_next()
        {
            return EventStoreContract.SecondAppendWithCurrentVersionAddsNext(
                new InMemoryEventStore(),
                TestContext.Current.CancellationToken);
        }

        [Fact]
        public Task Read_returns_events_in_version_order()
        {
            return EventStoreContract.ReadReturnsEventsInVersionOrder(
                new InMemoryEventStore(),
                TestContext.Current.CancellationToken);
        }

        [Fact]
        public Task Read_missing_stream_returns_empty()
        {
            return EventStoreContract.ReadMissingStreamReturnsEmpty(
                new InMemoryEventStore(),
                TestContext.Current.CancellationToken);
        }

        [Fact]
        public void Read_event_has_no_position_and_stored_event_has()
        {
            EventStoreContract.ReadEventHasNoPositionAndStoredEventHas();
        }

        [Fact]
        public Task Two_streams_keep_own_versions_and_share_position()
        {
            return EventStoreContract.TwoStreamsKeepOwnVersionsAndSharePosition(
                new InMemoryEventStore(),
                TestContext.Current.CancellationToken);
        }

        [Fact]
        public Task Read_after_cursor_skips_earlier_position()
        {
            return EventStoreContract.ReadAfterCursorSkipsEarlierPosition(
                new InMemoryEventStore(),
                TestContext.Current.CancellationToken);
        }

        [Fact]
        public Task Concurrent_appends_with_same_expected_version_keep_one_batch()
        {
            return EventStoreContract.ConcurrentAppendsWithSameExpectedVersionKeepOneBatch(
                new InMemoryEventStore(),
                TestContext.Current.CancellationToken);
        }
    }
}