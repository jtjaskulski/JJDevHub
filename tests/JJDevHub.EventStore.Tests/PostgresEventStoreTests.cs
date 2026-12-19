using JJDevHub.EventStore;
using JJDevHub.EventStore.Postgres;
using JJDevHub.Shared.Kernel;

using Npgsql;

using Shouldly;

namespace JJDevHub.EventStore.Tests
{
    public sealed class PostgresEventStoreTests(EventStorePostgres postgres) : IClassFixture<EventStorePostgres>
    {
        [Fact]
        [Trait("Category", "Integration")]
        public Task Second_append_with_same_expected_version_conflicts()
        {
            return EventStoreContract.SecondAppendWithSameExpectedVersionConflicts(
                Store(),
                TestContext.Current.CancellationToken);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public Task Append_empty_list_returns_stream_events_empty()
        {
            return EventStoreContract.AppendEmptyListReturnsStreamEventsEmpty(
                Store(),
                TestContext.Current.CancellationToken);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public Task Append_blank_stream_key_returns_stream_key_blank()
        {
            return EventStoreContract.AppendBlankStreamKeyReturnsStreamKeyBlank(
                Store(),
                TestContext.Current.CancellationToken);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public Task Second_append_with_current_version_adds_next()
        {
            return EventStoreContract.SecondAppendWithCurrentVersionAddsNext(
                Store(),
                TestContext.Current.CancellationToken);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public Task Read_returns_events_in_version_order()
        {
            return EventStoreContract.ReadReturnsEventsInVersionOrder(
                Store(),
                TestContext.Current.CancellationToken);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public Task Read_missing_stream_returns_empty()
        {
            return EventStoreContract.ReadMissingStreamReturnsEmpty(
                Store(),
                TestContext.Current.CancellationToken);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public Task Two_streams_keep_own_versions_and_share_position()
        {
            return EventStoreContract.TwoStreamsKeepOwnVersionsAndSharePosition(
                Store(),
                TestContext.Current.CancellationToken);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public Task Read_after_cursor_skips_earlier_position()
        {
            return EventStoreContract.ReadAfterCursorSkipsEarlierPosition(
                Store(),
                TestContext.Current.CancellationToken);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public Task Concurrent_appends_with_same_expected_version_keep_one_batch()
        {
            return EventStoreContract.ConcurrentAppendsWithSameExpectedVersionKeepOneBatch(
                Store(),
                TestContext.Current.CancellationToken);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Database_is_news_write()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var connection = new NpgsqlConnection(postgres.ConnectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand("SELECT current_database()", connection);
            object? value = await command.ExecuteScalarAsync(cancellationToken);

            value.ShouldBe("news_write");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Schema_has_stream_version_key_and_unique_position()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Dictionary<string, string> definitions = await DefinitionsAsync(cancellationToken);
            long sequences = await CountAsync(
                "SELECT COUNT(*) FROM pg_class WHERE relkind = 'S' AND relname = 'stream_position'",
                cancellationToken);

            definitions["stream_events_pkey"].Contains("PRIMARY KEY", StringComparison.Ordinal).ShouldBeTrue();
            definitions["stream_events_pkey"].Contains("stream_id", StringComparison.Ordinal).ShouldBeTrue();
            definitions["stream_events_pkey"].Contains("version", StringComparison.Ordinal).ShouldBeTrue();
            definitions["stream_events_position_key"].Contains("UNIQUE", StringComparison.Ordinal).ShouldBeTrue();
            definitions["stream_events_position_key"].Contains("position", StringComparison.Ordinal).ShouldBeTrue();
            definitions["stream_events_version_positive"].Contains("version > 0", StringComparison.Ordinal).ShouldBeTrue();
            sequences.ShouldBe(1L);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Consumed_sequence_value_is_a_hole_and_later_event_is_still_readable()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            long burned = await NextValueAsync(cancellationToken);
            StreamKey key = EventStoreContract.ArticleKey();
            Result appended = await Store().Append(key, 0, [EventStoreContract.Created("{\"n\":1}")], cancellationToken);
            Result<IReadOnlyList<StoredEvent>> later = await Store().ReadAfter(burned, cancellationToken);
            StoredEvent stored = later.Value.Single(item => item.StreamId == key.Value);

            appended.IsSuccess.ShouldBeTrue();
            later.IsSuccess.ShouldBeTrue();
            stored.Position.ShouldBeGreaterThan(burned);
            long rows = await CountPositionAsync(burned, cancellationToken);
            rows.ShouldBe(0L);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Apply_schema_twice_succeeds()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await EventStoreSchema.ApplyAsync(postgres.ConnectionString, cancellationToken);
            await EventStoreSchema.ApplyAsync(postgres.ConnectionString, cancellationToken);
            StreamKey key = EventStoreContract.ArticleKey();
            Result appended = await Store().Append(key, 0, [EventStoreContract.Created("{\"n\":1}")], cancellationToken);

            appended.IsSuccess.ShouldBeTrue();
        }

        private PostgresEventStore Store()
        {
            return new PostgresEventStore(postgres.ConnectionString);
        }

        private async Task<Dictionary<string, string>> DefinitionsAsync(CancellationToken cancellationToken)
        {
            const string Sql =
                """
                SELECT conname::text, pg_get_constraintdef(oid)
                FROM pg_constraint
                WHERE conrelid = 'stream_events'::regclass
                """;
            var definitions = new Dictionary<string, string>();
            await using var connection = new NpgsqlConnection(postgres.ConnectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(Sql, connection);
            await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                definitions[reader.GetString(0)] = reader.GetString(1);
            }

            return definitions;
        }

        private async Task<long> NextValueAsync(CancellationToken cancellationToken)
        {
            object? value = await ScalarAsync("SELECT nextval('stream_position')", cancellationToken);
            if (value is not long burned)
            {
                throw new InvalidOperationException("Sekwencja nie zwróciła pozycji.");
            }

            return burned;
        }

        private async Task<long> CountPositionAsync(long position, CancellationToken cancellationToken)
        {
            const string Sql = "SELECT COUNT(*) FROM stream_events WHERE position = @position";
            await using var connection = new NpgsqlConnection(postgres.ConnectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(Sql, connection);
            command.Parameters.Add(new NpgsqlParameter("position", position));
            object? value = await command.ExecuteScalarAsync(cancellationToken);
            if (value is not long count)
            {
                throw new InvalidOperationException("Licznik pozycji nie zwrócił liczby.");
            }

            return count;
        }

        private async Task<long> CountAsync(string sql, CancellationToken cancellationToken)
        {
            object? value = await ScalarAsync(sql, cancellationToken);
            if (value is not long count)
            {
                throw new InvalidOperationException("Licznik nie zwrócił liczby.");
            }

            return count;
        }

        private async Task<object?> ScalarAsync(string sql, CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(postgres.ConnectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(sql, connection);
            return await command.ExecuteScalarAsync(cancellationToken);
        }
    }
}