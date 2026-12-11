using System.Globalization;
using System.Text;

using Confluent.Kafka;

using JJDevHub.Shared.Kernel;

using Learning.Contracts;
using Learning.Contracts.Catalog;
using Learning.Infrastructure.Messaging;
using Learning.Infrastructure.Read;
using Learning.Projector;

using Microsoft.Extensions.Logging.Abstractions;

using Npgsql;

using Shouldly;

namespace Learning.Projector.Tests
{
    public sealed class CatalogProjectorTests(ProjectorStack stack) : IClassFixture<ProjectorStack>
    {
        private static readonly DateTimeOffset At = new(2026, 12, 10, 3, 4, 5, TimeSpan.Zero);

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Same_message_id_does_not_apply_twice()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Guid messageId = Guid.CreateVersion7();
            string payload = Lesson("once", At);
            using Session session = Open();
            await SeekEndAsync(session.Kafka, cancellationToken);
            await ProduceAsync(session.Producer, "once", payload, HeadersFor(messageId, EventName.For<LessonPublishedV1>(), 1), cancellationToken);
            await ProduceAsync(session.Producer, "once", payload, HeadersFor(messageId, EventName.For<LessonPublishedV1>(), 1), cancellationToken);
            List<ConsumeResult<string, string>> batch = await TakeAsync(session.Kafka, 2, cancellationToken);

            CatalogHandled first = await session.Consumer.HandleAsync(batch[0], cancellationToken);
            CatalogHandled second = await session.Consumer.HandleAsync(batch[1], cancellationToken);

            first.Registered.ShouldBeTrue();
            first.DeadLettered.ShouldBeFalse();
            second.Registered.ShouldBeFalse();
            second.DeadLettered.ShouldBeFalse();
            (await CountDocumentsAsync("once", cancellationToken)).ShouldBe(1);
            (await CountInboxAsync(messageId, cancellationToken)).ShouldBe(1);
            (await ReadDlqAsync(messageId, 0, cancellationToken)).Count.ShouldBe(0);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Unknown_type_goes_to_dlq_once()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Guid unknownId = Guid.CreateVersion7();
            Guid lessonId = Guid.CreateVersion7();
            string lesson = Lesson("after-unknown", At);
            using Session session = Open();
            await SeekEndAsync(session.Kafka, cancellationToken);
            await ProduceAsync(session.Producer, "lane", """{"slug":"ghost"}""", HeadersFor(unknownId, "learning.not-a-type.v1", 1), cancellationToken);
            await ProduceAsync(session.Producer, "lane", lesson, HeadersFor(lessonId, EventName.For<LessonPublishedV1>(), 1), cancellationToken);
            List<ConsumeResult<string, string>> batch = await TakeAsync(session.Kafka, 2, cancellationToken);

            CatalogHandled dead = await session.Consumer.HandleAsync(ById(batch, unknownId), cancellationToken);
            CatalogHandled applied = await session.Consumer.HandleAsync(ById(batch, lessonId), cancellationToken);

            dead.DeadLettered.ShouldBeTrue();
            dead.Registered.ShouldBeFalse();
            applied.Registered.ShouldBeTrue();
            (await CountInboxAsync(unknownId, cancellationToken)).ShouldBe(0);
            (await CountDocumentsAsync("after-unknown", cancellationToken)).ShouldBe(1);
            IReadOnlyList<ConsumeResult<string, string>> dlq = await ReadDlqAsync(unknownId, 1, cancellationToken);
            dlq.Count.ShouldBe(1);
            KafkaHeaderExtensions.Read(dlq[0].Message.Headers, KafkaDeadLetter.ErrorHeader).ShouldNotBeNullOrWhiteSpace();
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Schema_version_99_goes_to_dlq_once()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Guid messageId = Guid.CreateVersion7();
            string payload = Lesson("version-ninety-nine", At);
            using Session session = Open();
            await SeekEndAsync(session.Kafka, cancellationToken);
            await ProduceAsync(session.Producer, "version-ninety-nine", payload, HeadersFor(messageId, EventName.For<LessonPublishedV1>(), 99), cancellationToken);
            ConsumeResult<string, string> result = (await TakeAsync(session.Kafka, 1, cancellationToken))[0];

            CatalogHandled handled = await session.Consumer.HandleAsync(result, cancellationToken);

            handled.DeadLettered.ShouldBeTrue();
            handled.Registered.ShouldBeFalse();
            (await CountInboxAsync(messageId, cancellationToken)).ShouldBe(0);
            (await CountDocumentsAsync("version-ninety-nine", cancellationToken)).ShouldBe(0);
            IReadOnlyList<ConsumeResult<string, string>> dlq = await ReadDlqAsync(messageId, 1, cancellationToken);
            KafkaHeaderExtensions.Read(dlq[0].Message.Headers, KafkaDeadLetter.ErrorHeader).ShouldBe("zła schema-version");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task V1_and_v2_lessons_both_apply()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Guid oldId = Guid.CreateVersion7();
            Guid newId = Guid.CreateVersion7();
            string oldPayload = Lesson("stara-lekcja", At);
            string newPayload = ContractJson.Serialize(new LessonPublishedV2("nowa-lekcja", "basics", "Nowa", "New", "public", 1, At, "core"));
            using Session session = Open();
            await SeekEndAsync(session.Kafka, cancellationToken);
            await ProduceAsync(session.Producer, "stara-lekcja", oldPayload, HeadersFor(oldId, EventName.For<LessonPublishedV1>(), 1), cancellationToken);
            await ProduceAsync(session.Producer, "nowa-lekcja", newPayload, HeadersFor(newId, EventName.For<LessonPublishedV2>(), 2), cancellationToken);
            List<ConsumeResult<string, string>> batch = await TakeAsync(session.Kafka, 2, cancellationToken);

            CatalogHandled oldLesson = await session.Consumer.HandleAsync(ById(batch, oldId), cancellationToken);
            CatalogHandled newLesson = await session.Consumer.HandleAsync(ById(batch, newId), cancellationToken);
            StoredDocument oldDocument = await DocumentAsync("stara-lekcja", cancellationToken);
            StoredDocument newDocument = await DocumentAsync("nowa-lekcja", cancellationToken);

            oldLesson.Registered.ShouldBeTrue();
            oldLesson.DeadLettered.ShouldBeFalse();
            newLesson.Registered.ShouldBeTrue();
            newLesson.DeadLettered.ShouldBeFalse();
            ContractJson.Deserialize<LessonPublishedV2>(oldDocument.Payload).Level.ShouldBeNull();
            ContractJson.Deserialize<LessonPublishedV2>(newDocument.Payload).Level.ShouldBe("core");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Broken_json_of_a_known_type_goes_to_dlq_once()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Guid messageId = Guid.CreateVersion7();
            using Session session = Open();
            await SeekEndAsync(session.Kafka, cancellationToken);
            await ProduceAsync(session.Producer, "broken", "{", HeadersFor(messageId, EventName.For<LessonPublishedV1>(), 1), cancellationToken);
            ConsumeResult<string, string> result = (await TakeAsync(session.Kafka, 1, cancellationToken))[0];

            CatalogHandled handled = await session.Consumer.HandleAsync(result, cancellationToken);

            handled.DeadLettered.ShouldBeTrue();
            (await CountInboxAsync(messageId, cancellationToken)).ShouldBe(0);
            (await ReadDlqAsync(messageId, 1, cancellationToken)).Count.ShouldBe(1);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Read_rollback_does_not_commit_offset()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Guid messageId = Guid.CreateVersion7();
            string payload = Lesson("rolled-back", At);
            await ExecuteAsync(RejectSql, cancellationToken);
            try
            {
                using Session session = Open();
                await SeekEndAsync(session.Kafka, cancellationToken);
                await ProduceAsync(session.Producer, "rolled-back", payload, HeadersFor(messageId, EventName.For<LessonPublishedV1>(), 1), cancellationToken);
                ConsumeResult<string, string> result = (await TakeAsync(session.Kafka, 1, cancellationToken))[0];

                await Should.ThrowAsync<PostgresException>(() => session.Consumer.HandleOnceAsync(result, cancellationToken));

                (await CountInboxAsync(messageId, cancellationToken)).ShouldBe(0);
                (await CountDocumentsAsync("rolled-back", cancellationToken)).ShouldBe(0);
                Committed(session.Kafka, result.TopicPartition).ShouldBe(Offset.Unset);
                await ExecuteAsync(ClearRejectSql, cancellationToken);

                CatalogHandled handled = await session.Consumer.HandleOnceAsync(result, cancellationToken);

                handled.Registered.ShouldBeTrue();
                (await CountDocumentsAsync("rolled-back", cancellationToken)).ShouldBe(1);
                (await CountInboxAsync(messageId, cancellationToken)).ShouldBe(1);
                Committed(session.Kafka, result.TopicPartition).Value.ShouldBe(result.Offset.Value + 1);
            }
            finally
            {
                await ExecuteAsync(ClearRejectSql, cancellationToken);
            }
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Fifth_write_failure_goes_to_dlq_and_the_next_message_applies()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Guid poisonId = Guid.CreateVersion7();
            Guid recoveredId = Guid.CreateVersion7();
            string poison = Lesson("poisoned", At);
            string recovered = Lesson("recovered", At.AddMinutes(1));
            var failing = new PoisonProjection(poisonId, new PostgresCatalogProjection(stack.Read));
            using Session session = Open(failing, 5);
            await SeekEndAsync(session.Kafka, cancellationToken);
            await ProduceAsync(session.Producer, "lane", poison, HeadersFor(poisonId, EventName.For<LessonPublishedV1>(), 1), cancellationToken);
            await ProduceAsync(session.Producer, "lane", recovered, HeadersFor(recoveredId, EventName.For<LessonPublishedV1>(), 1), cancellationToken);
            List<ConsumeResult<string, string>> batch = await TakeAsync(session.Kafka, 2, cancellationToken);

            CatalogHandled dead = await session.Consumer.HandleAsync(ById(batch, poisonId), cancellationToken);
            CatalogHandled applied = await session.Consumer.HandleAsync(ById(batch, recoveredId), cancellationToken);

            dead.DeadLettered.ShouldBeTrue();
            dead.Registered.ShouldBeFalse();
            failing.PoisonCalls.ShouldBe(5);
            applied.Registered.ShouldBeTrue();
            (await CountDocumentsAsync("poisoned", cancellationToken)).ShouldBe(0);
            (await CountDocumentsAsync("recovered", cancellationToken)).ShouldBe(1);
            IReadOnlyList<ConsumeResult<string, string>> dlq = await ReadDlqAsync(poisonId, 1, cancellationToken);
            dlq[0].Message.Value.ShouldBe(poison);
            KafkaHeaderExtensions.Read(dlq[0].Message.Headers, KafkaDeadLetter.ErrorHeader).ShouldBe("zapis padł");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Older_occurred_at_does_not_replace_the_document()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            DateTimeOffset later = At.AddHours(2);
            DateTimeOffset earlier = At;
            string newer = Lesson("ordered", later);
            string older = Lesson("ordered", earlier);
            var projection = new PostgresCatalogProjection(stack.Read);
            Guid firstId = Guid.CreateVersion7();
            Guid secondId = Guid.CreateVersion7();

            bool first = await projection.ApplyAsync(firstId, Map(firstId, EventName.For<LessonPublishedV1>(), newer), cancellationToken);
            bool second = await projection.ApplyAsync(secondId, Map(secondId, EventName.For<LessonPublishedV1>(), older), cancellationToken);
            StoredDocument document = await DocumentAsync("ordered", cancellationToken);

            first.ShouldBeTrue();
            second.ShouldBeTrue();
            ContractJson.Deserialize<LessonPublishedV1>(document.Payload).OccurredAt.ShouldBe(later);
            document.UpdatedAt.ShouldBe(later);
            (await CountInboxAsync(firstId, cancellationToken)).ShouldBe(1);
            (await CountInboxAsync(secondId, cancellationToken)).ShouldBe(1);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Missing_occurred_at_still_overwrites()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            string current = Lesson("bare", At);
            const string stripped = """{"slug":"bare","courseSlug":"basics","titlePl":"Nowe","titleEn":"New","visibility":"students","order":2}""";
            var projection = new PostgresCatalogProjection(stack.Read);
            Guid firstId = Guid.CreateVersion7();
            Guid secondId = Guid.CreateVersion7();
            CatalogRow strippedRow = Map(secondId, EventName.For<LessonPublishedV1>(), stripped);

            await projection.ApplyAsync(firstId, Map(firstId, EventName.For<LessonPublishedV1>(), current), cancellationToken);
            bool replaced = await projection.ApplyAsync(secondId, strippedRow, cancellationToken);
            StoredDocument document = await DocumentAsync("bare", cancellationToken);

            strippedRow.ForceUpdate.ShouldBeTrue();
            replaced.ShouldBeTrue();
            LessonPublishedV1 stored = ContractJson.Deserialize<LessonPublishedV1>(document.Payload);
            stored.TitlePl.ShouldBe("Nowe");
            stored.Visibility.ShouldBe("students");
            stored.OccurredAt.ShouldBe(default);
            document.Visibility.ShouldBe("students");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Lesson_revised_replaces_the_same_lesson_row()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            string published = Lesson("revised", At);
            string revised = ContractJson.Serialize(new LessonRevisedV1("revised", "Nowa", "New", "# Nowe", "# New", "students", 3, At.AddMinutes(5)));
            var projection = new PostgresCatalogProjection(stack.Read);
            Guid publishedId = Guid.CreateVersion7();
            Guid revisedId = Guid.CreateVersion7();

            await projection.ApplyAsync(publishedId, Map(publishedId, EventName.For<LessonPublishedV1>(), published), cancellationToken);
            await projection.ApplyAsync(revisedId, Map(revisedId, EventName.For<LessonRevisedV1>(), revised), cancellationToken);
            StoredDocument document = await DocumentAsync("revised", cancellationToken);
            long rows = await CountDocumentsAsync("revised", cancellationToken);

            rows.ShouldBe(1);
            document.Kind.ShouldBe(CatalogKinds.Lesson);
            LessonRevisedV1 stored = ContractJson.Deserialize<LessonRevisedV1>(document.Payload);
            stored.TitlePl.ShouldBe("Nowa");
            stored.BodyPl.ShouldBe("# Nowe");
            stored.Visibility.ShouldBe("students");
            document.Visibility.ShouldBe("students");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Course_and_technology_keep_their_kinds()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            string technology = ContractJson.Serialize(new TechnologyPublishedV1("dotnet", "C#", "C#", "languages", At));
            string course = ContractJson.Serialize(new CoursePublishedV1("basics", "dotnet", "Podstawy", "Basics", "students", At));
            var projection = new PostgresCatalogProjection(stack.Read);
            Guid technologyId = Guid.CreateVersion7();
            Guid courseId = Guid.CreateVersion7();

            await projection.ApplyAsync(technologyId, Map(technologyId, EventName.For<TechnologyPublishedV1>(), technology), cancellationToken);
            await projection.ApplyAsync(courseId, Map(courseId, EventName.For<CoursePublishedV1>(), course), cancellationToken);
            StoredDocument technologyRow = await DocumentAsync("dotnet", cancellationToken);
            StoredDocument courseRow = await DocumentAsync("basics", cancellationToken);

            technologyRow.Kind.ShouldBe(CatalogKinds.Technology);
            technologyRow.Visibility.ShouldBe(CatalogKinds.PublicVisibility);
            ContractJson.Deserialize<TechnologyPublishedV1>(technologyRow.Payload).CategorySlug.ShouldBe("languages");
            courseRow.Kind.ShouldBe(CatalogKinds.Course);
            courseRow.Visibility.ShouldBe("students");
            ContractJson.Deserialize<CoursePublishedV1>(courseRow.Payload).TechnologySlug.ShouldBe("dotnet");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Inbox_primary_key_is_consumer_and_message_id()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;

            await ReadSchema.ApplyAsync(stack.Read, cancellationToken);
            IReadOnlyList<string> columns = await PrimaryKeyAsync("inbox_messages", cancellationToken);

            columns.ShouldBe(["consumer", "message_id"]);
        }

        private const string RejectSql =
            """
            CREATE OR REPLACE FUNCTION catalog_document_reject()
            RETURNS trigger
            LANGUAGE plpgsql
            AS $$
            BEGIN
                RAISE EXCEPTION 'catalog write failed';
            END;
            $$;

            DROP TRIGGER IF EXISTS catalog_document_reject ON catalog_document;

            CREATE TRIGGER catalog_document_reject
            BEFORE INSERT OR UPDATE ON catalog_document
            FOR EACH ROW
            EXECUTE FUNCTION catalog_document_reject();
            """;

        private const string ClearRejectSql =
            """
            DROP TRIGGER IF EXISTS catalog_document_reject ON catalog_document;
            DROP FUNCTION IF EXISTS catalog_document_reject();
            """;

        private Session Open()
        {
            return Open(new PostgresCatalogProjection(stack.Read), ProjectorSettings.DefaultMaxAttempts);
        }

        private Session Open(ICatalogProjection projection, int maxAttempts)
        {
            string group = "learning-projector-" + Guid.NewGuid().ToString("N");
            IProducer<string, string> producer = KafkaProducerFactory.Create(stack.Bootstrap, group);
            IConsumer<string, string> kafka = KafkaConsumerFactory.Create(stack.Bootstrap, group);
            kafka.Subscribe(KafkaTopics.Catalog);
            var consumer = new CatalogConsumer(
                projection,
                new KafkaDeadLetter(producer),
                kafka,
                NullLogger<CatalogConsumer>.Instance,
                TimeProvider.System,
                maxAttempts);
            return new Session(kafka, producer, consumer);
        }

        private static CatalogRow Map(Guid messageId, string type, string payload)
        {
            bool read = CatalogRows.TryRead(HeadersFor(messageId, type, 1), payload, out Guid id, out CatalogRow? row, out string reason);
            if (!read || row is null || id != messageId)
            {
                throw new InvalidOperationException(reason);
            }

            return row;
        }

        private static string Lesson(string slug, DateTimeOffset occurredAt)
        {
            return ContractJson.Serialize(new LessonPublishedV1(slug, "basics", "Wstęp", "Intro", "public", 0, occurredAt));
        }

        private static Headers HeadersFor(Guid messageId, string type, int schemaVersion)
        {
            var headers = new Headers();
            headers.Add(MessageHeaders.MessageId, Encoding.UTF8.GetBytes(messageId.ToString("D")));
            headers.Add(MessageHeaders.MessageType, Encoding.UTF8.GetBytes(type));
            headers.Add(MessageHeaders.SchemaVersion, Encoding.UTF8.GetBytes(schemaVersion.ToString(CultureInfo.InvariantCulture)));
            return headers;
        }

        private static async Task ProduceAsync(
            IProducer<string, string> producer,
            string key,
            string payload,
            Headers headers,
            CancellationToken cancellationToken)
        {
            await producer.ProduceAsync(
                KafkaTopics.Catalog,
                new Message<string, string> { Key = key, Value = payload, Headers = headers },
                cancellationToken);
        }

        private static Task SeekEndAsync(IConsumer<string, string> consumer, CancellationToken cancellationToken)
        {
            DateTimeOffset deadline = DateTimeOffset.UtcNow.AddSeconds(20);
            while (DateTimeOffset.UtcNow <= deadline)
            {
                cancellationToken.ThrowIfCancellationRequested();
                TopicPartition[] partitions = consumer.Assignment.ToArray();
                if (partitions.Length == 0)
                {
                    consumer.Consume(TimeSpan.FromMilliseconds(200));
                    continue;
                }

                if (TrySeekEnd(consumer, partitions))
                {
                    return Task.CompletedTask;
                }

                consumer.Consume(TimeSpan.FromMilliseconds(200));
            }

            throw new InvalidOperationException("Brak przypisania partycji.");
        }

        private static bool TrySeekEnd(IConsumer<string, string> consumer, TopicPartition[] partitions)
        {
            try
            {
                foreach (TopicPartition partition in partitions)
                {
                    consumer.Seek(new TopicPartitionOffset(partition, Offset.End));
                }

                return true;
            }
            catch (KafkaException exception) when (exception.Error.Code == ErrorCode.Local_State)
            {
                return false;
            }
        }

        private static async Task<List<ConsumeResult<string, string>>> TakeAsync(
            IConsumer<string, string> consumer,
            int count,
            CancellationToken cancellationToken)
        {
            var found = new List<ConsumeResult<string, string>>();
            DateTimeOffset deadline = DateTimeOffset.UtcNow.AddSeconds(30);
            while (found.Count < count)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (DateTimeOffset.UtcNow > deadline)
                {
                    throw new InvalidOperationException("Brak wiadomości.");
                }

                ConsumeResult<string, string>? result = consumer.Consume(TimeSpan.FromSeconds(1));
                if (result is null)
                {
                    continue;
                }

                found.Add(result);
            }

            return await Task.FromResult(found);
        }

        private static ConsumeResult<string, string> ById(IReadOnlyList<ConsumeResult<string, string>> batch, Guid messageId)
        {
            string text = messageId.ToString("D");
            foreach (ConsumeResult<string, string> result in batch)
            {
                if (KafkaHeaderExtensions.Read(result.Message.Headers, MessageHeaders.MessageId) == text)
                {
                    return result;
                }
            }

            throw new InvalidOperationException("Brak wiadomości.");
        }

        private async Task<IReadOnlyList<ConsumeResult<string, string>>> ReadDlqAsync(
            Guid messageId,
            int expected,
            CancellationToken cancellationToken)
        {
            string group = "learning-projector-dlq-" + Guid.NewGuid().ToString("N");
            using IConsumer<string, string> consumer = KafkaConsumerFactory.Create(stack.Bootstrap, group);
            consumer.Subscribe(KafkaDeadLetter.Topic);
            var matched = new List<ConsumeResult<string, string>>();
            DateTimeOffset deadline = DateTimeOffset.UtcNow.AddSeconds(expected == 0 ? 8 : 20);
            DateTimeOffset? quietAfter = null;
            string text = messageId.ToString("D");
            while (DateTimeOffset.UtcNow < deadline)
            {
                cancellationToken.ThrowIfCancellationRequested();
                ConsumeResult<string, string>? result = consumer.Consume(TimeSpan.FromMilliseconds(250));
                if (consumer.Assignment.Count > 0 && quietAfter is null)
                {
                    quietAfter = DateTimeOffset.UtcNow.AddSeconds(3);
                }

                if (result is null)
                {
                    if (expected == 0 && quietAfter is not null && DateTimeOffset.UtcNow >= quietAfter.Value)
                    {
                        break;
                    }

                    if (expected > 0 && matched.Count == expected)
                    {
                        break;
                    }

                    continue;
                }

                if (KafkaHeaderExtensions.Read(result.Message.Headers, MessageHeaders.MessageId) == text)
                {
                    matched.Add(result);
                }
            }

            if (quietAfter is null)
            {
                throw new InvalidOperationException("Brak przypisania DLQ.");
            }

            matched.Count.ShouldBe(expected);
            return matched;
        }

        private static Offset Committed(IConsumer<string, string> consumer, TopicPartition partition)
        {
            List<TopicPartitionOffset> committed = consumer.Committed([partition], TimeSpan.FromSeconds(10));
            if (committed.Count == 0)
            {
                return Offset.Unset;
            }

            return committed[0].Offset;
        }

        private async Task<long> CountDocumentsAsync(string slug, CancellationToken cancellationToken)
        {
            return await ScalarAsync(
                "SELECT COUNT(*) FROM catalog_document WHERE slug = @slug",
                cancellationToken,
                new NpgsqlParameter("slug", slug));
        }

        private async Task<long> CountInboxAsync(Guid messageId, CancellationToken cancellationToken)
        {
            return await ScalarAsync(
                "SELECT COUNT(*) FROM inbox_messages WHERE message_id = @message_id",
                cancellationToken,
                new NpgsqlParameter("message_id", messageId));
        }

        private async Task<StoredDocument> DocumentAsync(string slug, CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(stack.Read);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(
                """
                SELECT kind, slug, payload, visibility, updated_at
                FROM catalog_document
                WHERE slug = @slug
                """,
                connection);
            command.Parameters.Add(new NpgsqlParameter("slug", slug));
            await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                throw new InvalidOperationException("Brak dokumentu.");
            }

            return new StoredDocument(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetFieldValue<DateTimeOffset>(4));
        }

        private async Task<IReadOnlyList<string>> PrimaryKeyAsync(string table, CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(stack.Read);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(
                """
                SELECT a.attname
                FROM pg_index i
                JOIN pg_attribute a ON a.attrelid = i.indrelid AND a.attnum = ANY (i.indkey)
                WHERE i.indrelid = @table::regclass
                  AND i.indisprimary
                ORDER BY array_position(i.indkey, a.attnum)
                """,
                connection);
            command.Parameters.Add(new NpgsqlParameter("table", table));
            await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            var names = new List<string>();
            while (await reader.ReadAsync(cancellationToken))
            {
                names.Add(reader.GetString(0));
            }

            return names;
        }

        private async Task<long> ScalarAsync(string sql, CancellationToken cancellationToken, NpgsqlParameter parameter)
        {
            await using var connection = new NpgsqlConnection(stack.Read);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.Add(parameter);
            object? scalar = await command.ExecuteScalarAsync(cancellationToken);
            if (scalar is not long count)
            {
                throw new InvalidOperationException("Brak liczby.");
            }

            return count;
        }

        private async Task ExecuteAsync(string sql, CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(stack.Read);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(sql, connection);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        private sealed class Session(IConsumer<string, string> kafka, IProducer<string, string> producer, CatalogConsumer consumer) : IDisposable
        {
            public IConsumer<string, string> Kafka { get; } = kafka;

            public IProducer<string, string> Producer { get; } = producer;

            public CatalogConsumer Consumer { get; } = consumer;

            public void Dispose()
            {
                Kafka.Dispose();
                Producer.Dispose();
            }
        }

        private sealed class PoisonProjection(Guid poison, ICatalogProjection real) : ICatalogProjection
        {
            public int PoisonCalls { get; private set; }

            public Task<bool> ApplyAsync(Guid messageId, CatalogRow row, CancellationToken cancellationToken)
            {
                if (messageId == poison)
                {
                    PoisonCalls++;
                    throw new InvalidOperationException("zapis padł");
                }

                return real.ApplyAsync(messageId, row, cancellationToken);
            }
        }

        private sealed record StoredDocument(string Kind, string Slug, string Payload, string Visibility, DateTimeOffset UpdatedAt);
    }
}