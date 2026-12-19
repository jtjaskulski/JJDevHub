using Shouldly;

namespace JJDevHub.Integration.Tests
{
    [Collection(nameof(IntegrationCollection))]
    public sealed class KafkaScriptTests
    {
        [Fact]
        public void Create_topics_script_lists_dictionary_and_dlq()
        {
            string path = Path.Combine(RepositoryRoot(), "deploy", "kafka", "create-topics.sh");
            string[] topics =
            [
                "learning.catalog",
                "learning.integration",
                "news.articles",
                "news.articles.dlq",
                "identity.registration",
                "learning.enrollment",
                "cv.sections",
                "contact.integration",
                "audit.events",
                "learning.catalog.dlq",
            ];
            List<string> creates = [];
            foreach (string line in File.ReadAllLines(path))
            {
                if (line.Contains("--create", StringComparison.Ordinal))
                {
                    creates.Add(line);
                }
            }

            creates.Count.ShouldBe(topics.Length);
            for (int index = 0; index < topics.Length; index++)
            {
                string line = creates[index];
                string topic = topics[index];
                line.ShouldContain($"--topic {topic} --partitions");
                line.ShouldContain("--if-not-exists");
                line.ShouldContain("--replication-factor 1");
                line.ShouldContain(Partitions(topic));
            }

            string[] compact = creates
                .Where(line => line.Contains("cleanup.policy=compact", StringComparison.Ordinal))
                .ToArray();
            compact.Length.ShouldBe(1);
            compact[0].ShouldContain("--topic learning.integration --partitions");
        }

        [Fact]
        public void App_host_does_not_reference_aspire_hosting_kafka()
        {
            string root = RepositoryRoot();
            string appHost = File.ReadAllText(Path.Combine(root, "src", "apphost", "JJDevHub.AppHost", "AppHost.cs"));
            string project = File.ReadAllText(Path.Combine(root, "src", "apphost", "JJDevHub.AppHost", "JJDevHub.AppHost.csproj"));

            appHost.ShouldNotContain("Aspire.Hosting.Kafka");
            appHost.ShouldNotContain("AddKafka");
            project.ShouldNotContain("Aspire.Hosting.Kafka");
            project.ShouldNotContain("AddKafka");
        }

        [Fact]
        public void Tunnel_does_not_route_kafka_port()
        {
            string tunnel = File.ReadAllText(Path.Combine(RepositoryRoot(), "deploy", "cloudflare", "config.yml"));
            tunnel.ShouldNotContain("9092");
        }

        private static string Partitions(string topic)
        {
            if (topic is "learning.catalog" or "learning.integration" or "learning.enrollment" or "cv.sections")
            {
                return "--partitions 3";
            }

            return "--partitions 1";
        }

        private static string RepositoryRoot()
        {
            DirectoryInfo? directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null)
            {
                if (File.Exists(Path.Combine(directory.FullName, "JJDevHub.slnx")))
                {
                    return directory.FullName;
                }

                directory = directory.Parent;
            }

            throw new InvalidOperationException("Brak korzenia repozytorium.");
        }
    }
}