using System.Globalization;
using System.Text;

using Confluent.Kafka;

using Cv.Infrastructure.Read;
using Cv.Projector;

using JJDevHub.Shared.Kernel;

using Learning.Contracts;
using Learning.Contracts.Integration;

using Npgsql;

using Shouldly;

namespace Cv.Projector.Tests
{
    public sealed class StaleVersionTests(CvReadPostgres postgres) : IClassFixture<CvReadPostgres>
    {
        private static readonly DateTimeOffset At = new(2026, 12, 11, 18, 0, 0, TimeSpan.Zero);

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Older_state_does_not_overwrite_newer_copy()
        {
            await ApplyTechnologyAsync(Guid.CreateVersion7(), "stale", "Nowa", "New", false, 5);
            await ApplyTechnologyAsync(Guid.CreateVersion7(), "stale", "Stara", "Old", true, 4);

            TechnologyCopy? copy = await FindAsync("stale");

            copy.ShouldBe(new TechnologyCopy("stale", "Nowa", "New", false, 5));
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Equal_state_version_overwrites_the_copy()
        {
            await ApplyTechnologyAsync(Guid.CreateVersion7(), "equal", "Pierwsza", "First", false, 5);
            await ApplyTechnologyAsync(Guid.CreateVersion7(), "equal", "Druga", "Second", false, 5);

            TechnologyCopy? copy = await FindAsync("equal");

            copy.ShouldBe(new TechnologyCopy("equal", "Druga", "Second", false, 5));
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Newer_state_replaces_name_and_deleted_flag()
        {
            await ApplyTechnologyAsync(Guid.CreateVersion7(), "newer", "Stara", "Old", true, 2);
            await ApplyTechnologyAsync(Guid.CreateVersion7(), "newer", "Nowa", "New", false, 6);

            TechnologyCopy? copy = await FindAsync("newer");

            copy.ShouldBe(new TechnologyCopy("newer", "Nowa", "New", false, 6));
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Deleted_technology_keeps_the_row()
        {
            await ApplyTechnologyAsync(Guid.CreateVersion7(), "gone", "Jest", "Here", false, 1);
            await ApplyTechnologyAsync(Guid.CreateVersion7(), "gone", "Jest", "Here", true, 2);

            TechnologyCopy? copy = await FindAsync("gone");

            copy.ShouldBe(new TechnologyCopy("gone", "Jest", "Here", true, 2));
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Same_message_id_does_not_change_the_copy()
        {
            Guid messageId = Guid.CreateVersion7();
            await ApplyTechnologyAsync(messageId, "duplicate", "Nowa", "New", false, 5);
            await ApplyTechnologyAsync(messageId, "duplicate", "Inna", "Other", true, 9);

            TechnologyCopy? copy = await FindAsync("duplicate");
            int remembered = await InboxCountAsync(messageId);

            copy.ShouldBe(new TechnologyCopy("duplicate", "Nowa", "New", false, 5));
            remembered.ShouldBe(1);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Course_kind_keeps_inbox_and_skips_technology_copy()
        {
            Guid messageId = Guid.CreateVersion7();
            var state = new IntegrationStateV1(IntegrationStateV1.CourseKind, "kurs", "Kurs", "Course", false, At, 3);
            await LearningIntegrationConsumer.ApplyAsync(
                postgres.ConnectionString,
                Record(KafkaTopics.Integration, "kurs", ContractJson.Serialize(state), messageId, EventName.For<IntegrationStateV1>(), 1),
                TestContext.Current.CancellationToken);

            TechnologyCopy? copy = await FindAsync("kurs");
            int remembered = await InboxCountAsync(messageId);

            copy.ShouldBeNull();
            remembered.ShouldBe(1);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Rejected_message_with_id_does_not_insert_a_copy()
        {
            Guid messageId = Guid.CreateVersion7();
            await LearningIntegrationConsumer.ApplyAsync(
                postgres.ConnectionString,
                Record(KafkaTopics.Integration, "ghost", """{"slug":"ghost"}""", messageId, "learning.not-a-type.v1", 1),
                TestContext.Current.CancellationToken);

            TechnologyCopy? copy = await FindAsync("ghost");
            int remembered = await InboxCountAsync(messageId);

            copy.ShouldBeNull();
            remembered.ShouldBe(1);
        }

        private async Task ApplyTechnologyAsync(
            Guid messageId,
            string slug,
            string namePl,
            string nameEn,
            bool deleted,
            int stateVersion)
        {
            var state = new IntegrationStateV1(
                IntegrationStateV1.TechnologyKind,
                slug,
                namePl,
                nameEn,
                deleted,
                At,
                stateVersion);
            await LearningIntegrationConsumer.ApplyAsync(
                postgres.ConnectionString,
                Record(KafkaTopics.Integration, slug, ContractJson.Serialize(state), messageId, EventName.For<IntegrationStateV1>(), 1),
                TestContext.Current.CancellationToken);
        }

        private async Task<TechnologyCopy?> FindAsync(string slug)
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var connection = new NpgsqlConnection(postgres.ConnectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(
                """
                SELECT name_pl, name_en, deleted, state_version
                FROM technology_copy
                WHERE slug = @slug
                """,
                connection);
            command.Parameters.Add(new NpgsqlParameter("slug", slug));
            await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return new TechnologyCopy(slug, reader.GetString(0), reader.GetString(1), reader.GetBoolean(2), reader.GetInt32(3));
        }

        private async Task<int> InboxCountAsync(Guid messageId)
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var connection = new NpgsqlConnection(postgres.ConnectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(
                """
                SELECT COUNT(*)
                FROM inbox_messages
                WHERE consumer = @consumer AND message_id = @message_id
                """,
                connection);
            command.Parameters.Add(new NpgsqlParameter("consumer", CvReadSchema.ConsumerName));
            command.Parameters.Add(new NpgsqlParameter("message_id", messageId));
            object? value = await command.ExecuteScalarAsync(cancellationToken);
            return Convert.ToInt32(value, CultureInfo.InvariantCulture);
        }

        private static ConsumeResult<string, string> Record(
            string topic,
            string key,
            string payload,
            Guid messageId,
            string type,
            int schemaVersion)
        {
            var headers = new Headers();
            headers.Add(MessageHeaders.MessageId, Encoding.UTF8.GetBytes(messageId.ToString("D")));
            headers.Add(MessageHeaders.MessageType, Encoding.UTF8.GetBytes(type));
            headers.Add(MessageHeaders.SchemaVersion, Encoding.UTF8.GetBytes(schemaVersion.ToString(CultureInfo.InvariantCulture)));
            return new ConsumeResult<string, string>
            {
                Topic = topic,
                Message = new Message<string, string>
                {
                    Key = key,
                    Value = payload,
                    Headers = headers,
                },
            };
        }
    }
}