using System.Globalization;
using System.Text;

using Confluent.Kafka;

using Cv.Infrastructure.Read;
using Cv.Projector;

using JJDevHub.Shared.Kernel;

using Learning.Contracts;
using Learning.Contracts.Integration;

using Shouldly;

namespace Cv.Projector.Tests
{
    public sealed class IntegrationMessageTests
    {
        private static readonly DateTimeOffset At = new(2026, 12, 11, 18, 0, 0, TimeSpan.Zero);

        [Fact]
        public async Task Blank_connection_string_is_rejected()
        {
            InvalidOperationException exception = await Should.ThrowAsync<InvalidOperationException>(() =>
                TechnologyCopyStore.SaveAsync("  ", Guid.CreateVersion7(), null, TestContext.Current.CancellationToken));

            exception.Message.ShouldBe("Brak connection stringa cv-read.");
        }

        [Fact]
        public async Task Other_topic_is_ignored()
        {
            ConsumeResult<string, string> record = Record("news.articles", "linq", "{}", Guid.CreateVersion7(), EventName.For<IntegrationStateV1>(), 1);

            await LearningIntegrationConsumer.ApplyAsync("Host=invalid", record, TestContext.Current.CancellationToken);

            IntegrationMessages.Read(record).Persist.ShouldBeFalse();
        }

        [Fact]
        public async Task Missing_message_id_is_ignored()
        {
            var record = new ConsumeResult<string, string>
            {
                Topic = KafkaTopics.Integration,
                Message = new Message<string, string>
                {
                    Key = "linq",
                    Value = "{}",
                    Headers = new Headers(),
                },
            };

            await LearningIntegrationConsumer.ApplyAsync("Host=invalid", record, TestContext.Current.CancellationToken);

            IntegrationRead read = IntegrationMessages.Read(record);
            read.Persist.ShouldBeFalse();
            read.MessageId.ShouldBeNull();
            read.Copy.ShouldBeNull();
        }

        [Fact]
        public void Unknown_message_type_is_rejected()
        {
            Guid messageId = Guid.CreateVersion7();
            ConsumeResult<string, string> record = Record(
                KafkaTopics.Integration,
                "linq",
                """{"kind":"technology","slug":"linq","namePl":"LINQ","nameEn":"LINQ","deleted":false,"occurredAt":"2026-12-11T18:00:00+00:00","stateVersion":4}""",
                messageId,
                "learning.not-a-type.v1",
                1);

            IntegrationRead read = IntegrationMessages.Read(record);

            read.Persist.ShouldBeTrue();
            read.MessageId.ShouldBe(messageId);
            read.Copy.ShouldBeNull();
        }

        [Fact]
        public void Schema_version_other_than_one_is_rejected()
        {
            Guid messageId = Guid.CreateVersion7();
            ConsumeResult<string, string> record = Record(
                KafkaTopics.Integration,
                "linq",
                TechnologyJson("linq", "LINQ", "LINQ", false, 4),
                messageId,
                EventName.For<IntegrationStateV1>(),
                2);

            IntegrationRead read = IntegrationMessages.Read(record);

            read.Persist.ShouldBeTrue();
            read.MessageId.ShouldBe(messageId);
            read.Copy.ShouldBeNull();
        }

        [Fact]
        public void Payload_slug_must_match_the_key()
        {
            Guid messageId = Guid.CreateVersion7();
            ConsumeResult<string, string> record = Record(
                KafkaTopics.Integration,
                "linq",
                TechnologyJson("other", "LINQ", "LINQ", false, 4),
                messageId,
                EventName.For<IntegrationStateV1>(),
                1);

            IntegrationRead read = IntegrationMessages.Read(record);

            read.Persist.ShouldBeTrue();
            read.MessageId.ShouldBe(messageId);
            read.Copy.ShouldBeNull();
        }

        [Fact]
        public void State_version_below_one_is_rejected()
        {
            Guid messageId = Guid.CreateVersion7();
            ConsumeResult<string, string> record = Record(
                KafkaTopics.Integration,
                "linq",
                TechnologyJson("linq", "LINQ", "LINQ", false, 0),
                messageId,
                EventName.For<IntegrationStateV1>(),
                1);

            IntegrationRead read = IntegrationMessages.Read(record);

            read.Persist.ShouldBeTrue();
            read.MessageId.ShouldBe(messageId);
            read.Copy.ShouldBeNull();
        }

        private static string TechnologyJson(string slug, string namePl, string nameEn, bool deleted, int stateVersion)
        {
            var state = new IntegrationStateV1(IntegrationStateV1.TechnologyKind, slug, namePl, nameEn, deleted, At, stateVersion);
            return ContractJson.Serialize(state);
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