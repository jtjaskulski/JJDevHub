using Confluent.Kafka;
using Confluent.Kafka.Admin;

using Shouldly;

namespace JJDevHub.Integration.Tests
{
    [Collection(nameof(IntegrationCollection))]
    public sealed class KafkaTopicsTests(KafkaBroker broker) : IClassFixture<KafkaBroker>
    {
        private static readonly string[] OnePartition =
        [
            "news.articles",
            "news.articles.dlq",
            "identity.registration",
            "contact.integration",
            "audit.events",
            "learning.catalog.dlq",
        ];

        private static readonly string[] UserTopicNames =
        [
            "audit.events",
            "contact.integration",
            "cv.sections",
            "identity.registration",
            "learning.catalog",
            "learning.catalog.dlq",
            "learning.enrollment",
            "learning.integration",
            "news.articles",
            "news.articles.dlq",
        ];

        [Fact]
        [Trait("Category", "Integration")]
        public void Catalog_topic_has_three_partitions_and_unknown_topic_is_not_created()
        {
            using IAdminClient admin = broker.Admin();
            TopicMetadata catalog = ReadTopic(admin, "learning.catalog");
            ErrorCode unknown = UnknownTopic(admin);
            Metadata all = admin.GetMetadata(TimeSpan.FromSeconds(30));

            catalog.Error.Code.ShouldBe(ErrorCode.NoError);
            catalog.Partitions.Count.ShouldBe(3);
            unknown.ShouldBe(ErrorCode.UnknownTopicOrPart);
            all.Topics.ShouldNotContain(topic => topic.Topic == "typo.topic" && topic.Error.Code == ErrorCode.NoError);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Integration_topic_is_compacted_with_three_partitions()
        {
            using IAdminClient admin = broker.Admin();
            TopicMetadata topic = ReadTopic(admin, "learning.integration");
            string policy = await CleanupPolicy(admin, "learning.integration");

            topic.Error.Code.ShouldBe(ErrorCode.NoError);
            topic.Partitions.Count.ShouldBe(3);
            policy.ShouldBe("compact");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Enrollment_topic_has_three_partitions_and_delete_policy()
        {
            using IAdminClient admin = broker.Admin();
            TopicMetadata topic = ReadTopic(admin, "learning.enrollment");
            string policy = await CleanupPolicy(admin, "learning.enrollment");

            topic.Error.Code.ShouldBe(ErrorCode.NoError);
            topic.Partitions.Count.ShouldBe(3);
            policy.ShouldBe("delete");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Sections_topic_has_three_partitions_and_delete_policy()
        {
            using IAdminClient admin = broker.Admin();
            TopicMetadata topic = ReadTopic(admin, "cv.sections");
            string policy = await CleanupPolicy(admin, "cv.sections");

            topic.Error.Code.ShouldBe(ErrorCode.NoError);
            topic.Partitions.Count.ShouldBe(3);
            policy.ShouldBe("delete");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Other_topics_have_one_partition_and_delete_policy()
        {
            using IAdminClient admin = broker.Admin();
            Metadata metadata = admin.GetMetadata(TimeSpan.FromSeconds(30));
            foreach (string name in OnePartition)
            {
                TopicMetadata topic = metadata.Topics.Single(item => item.Topic == name);
                string policy = await CleanupPolicy(admin, name);
                topic.Error.Code.ShouldBe(ErrorCode.NoError);
                topic.Partitions.Count.ShouldBe(1);
                policy.ShouldBe("delete");
            }

            UserTopics(metadata).ShouldBe(UserTopicNames);
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Create_topics_script_is_idempotent()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using IAdminClient admin = broker.Admin();
            string[] before = UserTopics(admin.GetMetadata(TimeSpan.FromSeconds(30)));
            long code = await broker.CreateTopicsAsync(cancellationToken);
            string[] after = UserTopics(admin.GetMetadata(TimeSpan.FromSeconds(30)));

            code.ShouldBe(0);
            after.ShouldBe(before);
        }

        private static TopicMetadata ReadTopic(IAdminClient admin, string name)
        {
            Metadata metadata = admin.GetMetadata(name, TimeSpan.FromSeconds(30));
            return metadata.Topics.Single(topic => topic.Topic == name);
        }

        private static ErrorCode UnknownTopic(IAdminClient admin)
        {
            try
            {
                Metadata metadata = admin.GetMetadata("typo.topic", TimeSpan.FromSeconds(30));
                return metadata.Topics.Single(topic => topic.Topic == "typo.topic").Error.Code;
            }
            catch (KafkaException exception)
            {
                return exception.Error.Code;
            }
        }

        private static async Task<string> CleanupPolicy(IAdminClient admin, string name)
        {
            var resource = new ConfigResource
            {
                Type = ResourceType.Topic,
                Name = name,
            };
            List<DescribeConfigsResult> described = await admin.DescribeConfigsAsync(
                [resource],
                new DescribeConfigsOptions { RequestTimeout = TimeSpan.FromSeconds(30) });
            DescribeConfigsResult result = described.Single();
            if (!result.Entries.TryGetValue("cleanup.policy", out ConfigEntryResult? entry) || entry.Value is null)
            {
                throw new InvalidOperationException($"Brak cleanup.policy dla {name}.");
            }

            return entry.Value;
        }

        private static string[] UserTopics(Metadata metadata)
        {
            return metadata.Topics
                .Select(topic => topic.Topic)
                .Where(name => !name.StartsWith("__", StringComparison.Ordinal))
                .Order(StringComparer.Ordinal)
                .ToArray();
        }
    }
}