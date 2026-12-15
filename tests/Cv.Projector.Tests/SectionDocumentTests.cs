using System.Globalization;
using System.Text;
using System.Text.Json;

using Confluent.Kafka;

using Cv.Contracts;
using Cv.Projector;

using JJDevHub.Shared.Kernel;

using Npgsql;

using Shouldly;

namespace Cv.Projector.Tests
{
    public sealed class SectionDocumentTests(CvReadPostgres postgres) : IClassFixture<CvReadPostgres>
    {
        private static readonly DateTimeOffset At = new(2026, 12, 11, 18, 0, 0, TimeSpan.Zero);

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Section_created_lands_in_section_document()
        {
            Guid id = Guid.CreateVersion7();
            string payload = ContractJson.Serialize(new PositionCreatedV1("Firma", "Company", At));

            await ApplyAsync(id, payload, EventName.For<PositionCreatedV1>(), 1);

            Stored? row = await FindAsync("position", id);
            row.ShouldNotBeNull();
            row.Hidden.ShouldBeFalse();
            row.Removed.ShouldBeFalse();
            row.Version.ShouldBe(1);
            Text(row.Payload).ShouldBe("Firma");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Hidden_revision_updates_the_document()
        {
            Guid id = Guid.CreateVersion7();
            await ApplyAsync(id, ContractJson.Serialize(new PositionCreatedV1("Firma", "Company", At)), EventName.For<PositionCreatedV1>(), 1);
            await ApplyAsync(id, ContractJson.Serialize(new PositionRevisedV1("Nowa", "New", At, true)), EventName.For<PositionRevisedV1>(), 2);

            Stored? row = await FindAsync("position", id);
            row.ShouldNotBeNull();
            row.Hidden.ShouldBeTrue();
            row.Removed.ShouldBeFalse();
            row.Version.ShouldBe(2);
            Text(row.Payload).ShouldBe("Nowa");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Older_section_version_does_not_overwrite()
        {
            Guid id = Guid.CreateVersion7();
            await ApplyAsync(id, ContractJson.Serialize(new PositionCreatedV1("Nowa", "New", At)), EventName.For<PositionCreatedV1>(), 2);
            await ApplyAsync(id, ContractJson.Serialize(new PositionCreatedV1("Stara", "Old", At)), EventName.For<PositionCreatedV1>(), 1);

            Stored? row = await FindAsync("position", id);
            row.ShouldNotBeNull();
            row.Version.ShouldBe(2);
            Text(row.Payload).ShouldBe("Nowa");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Skill_removed_marks_the_row()
        {
            Guid id = Guid.CreateVersion7();
            await ApplyAsync(id, ContractJson.Serialize(new SkillCreatedV1("dotnet", "daily", At)), EventName.For<SkillCreatedV1>(), 1);
            await ApplyAsync(id, ContractJson.Serialize(new SkillRemovedV1(At)), EventName.For<SkillRemovedV1>(), 2);

            Stored? row = await FindAsync("skill", id);
            row.ShouldNotBeNull();
            row.Removed.ShouldBeTrue();
            row.Version.ShouldBe(2);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Payload_without_hidden_reads_as_visible()
        {
            Guid id = Guid.CreateVersion7();
            string payload = """{"textPl":"Firma","textEn":"Company","occurredAt":"2026-12-11T18:00:00+00:00"}""";

            await ApplyAsync(id, payload, EventName.For<PositionCreatedV1>(), 1);

            Stored? row = await FindAsync("position", id);
            row.ShouldNotBeNull();
            row.Hidden.ShouldBeFalse();
            Text(row.Payload).ShouldBe("Firma");
        }

        private async Task ApplyAsync(Guid id, string payload, string type, int streamVersion)
        {
            await SectionConsumer.ApplyAsync(
                postgres.ConnectionString,
                Record(id.ToString("D"), payload, Guid.CreateVersion7(), type, streamVersion),
                TestContext.Current.CancellationToken);
        }

        private async Task<Stored?> FindAsync(string kind, Guid id)
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var connection = new NpgsqlConnection(postgres.ConnectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(
                """
                SELECT payload::text, hidden, removed, version
                FROM section_document
                WHERE kind = @kind AND id = @id
                """,
                connection);
            command.Parameters.Add(new NpgsqlParameter("kind", kind));
            command.Parameters.Add(new NpgsqlParameter("id", id));
            await using NpgsqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            return new Stored(reader.GetString(0), reader.GetBoolean(1), reader.GetBoolean(2), reader.GetInt32(3));
        }

        private static string Text(string payload)
        {
            using JsonDocument document = JsonDocument.Parse(payload);
            return document.RootElement.GetProperty("textPl").GetString() ?? "";
        }

        private static ConsumeResult<string, string> Record(string key, string payload, Guid messageId, string type, int streamVersion)
        {
            var headers = new Headers();
            headers.Add(MessageHeaders.MessageId, Encoding.UTF8.GetBytes(messageId.ToString("D")));
            headers.Add(MessageHeaders.MessageType, Encoding.UTF8.GetBytes(type));
            headers.Add(MessageHeaders.SchemaVersion, Encoding.UTF8.GetBytes("1"));
            headers.Add(MessageHeaders.StreamVersion, Encoding.UTF8.GetBytes(streamVersion.ToString(CultureInfo.InvariantCulture)));
            return new ConsumeResult<string, string>
            {
                Topic = KafkaTopics.Sections,
                Message = new Message<string, string>
                {
                    Key = key,
                    Value = payload,
                    Headers = headers,
                },
            };
        }

        private sealed record Stored(string Payload, bool Hidden, bool Removed, int Version);
    }
}