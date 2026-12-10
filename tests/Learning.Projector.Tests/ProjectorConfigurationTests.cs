using Confluent.Kafka;

using Learning.Infrastructure.Messaging;
using Learning.Projector;

using Microsoft.Extensions.Configuration;

using Shouldly;

namespace Learning.Projector.Tests
{
    public sealed class ProjectorConfigurationTests
    {
        [Fact]
        public void Consumer_uses_manual_commit()
        {
            ConsumerConfig config = KafkaConsumerFactory.CreateConfig("localhost:9092");

            config.EnableAutoCommit.ShouldBe(false);
            config.EnableAutoOffsetStore.ShouldBe(false);
            config.AutoOffsetReset.ShouldBe(AutoOffsetReset.Earliest);
            config.PartitionAssignmentStrategy.ShouldBe(PartitionAssignmentStrategy.CooperativeSticky);
            config.AllowAutoCreateTopics.ShouldBe(false);
            config.GroupId.ShouldBe("learning-projector");
            config.ClientId.ShouldBe(KafkaConsumerFactory.GroupId);
            KafkaConsumerFactory.GroupId.ShouldBe("learning-projector");
        }

        [Fact]
        public void Consumer_rejects_blank_bootstrap()
        {
            Should.Throw<InvalidOperationException>(() => KafkaConsumerFactory.CreateConfig("  "));
        }

        [Fact]
        public void Projector_reads_only_the_read_connection()
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:learning-read"] = "Host=localhost;Database=learning_read",
                    ["Kafka:BootstrapServers"] = "localhost:9092",
                })
                .Build();

            ProjectorSettings settings = ProjectorSettings.Read(configuration);
            string root = RepositoryRoot();
            string program = File.ReadAllText(Path.Combine(root, "src", "services", "Learning", "Learning.Projector", "Program.cs"));
            string settingsSource = File.ReadAllText(Path.Combine(root, "src", "services", "Learning", "Learning.Projector", "ProjectorSettings.cs"));

            settings.ReadConnectionString.ShouldBe("Host=localhost;Database=learning_read");
            settings.BootstrapServers.ShouldBe("localhost:9092");
            settings.MaxAttempts.ShouldBe(ProjectorSettings.DefaultMaxAttempts);
            ProjectorSettings.DefaultMaxAttempts.ShouldBe(5);
            settingsSource.ShouldContain("learning-read");
            settingsSource.ShouldNotContain("learning-write");
            program.ShouldNotContain("learning-write");
        }

        [Fact]
        public void Zero_attempts_are_rejected()
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:learning-read"] = "Host=localhost;Database=learning_read",
                    ["Kafka:BootstrapServers"] = "localhost:9092",
                    ["Projector:MaxAttempts"] = "0",
                })
                .Build();

            Should.Throw<InvalidOperationException>(() => ProjectorSettings.Read(configuration));
        }

        private static string RepositoryRoot()
        {
            DirectoryInfo? directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null)
            {
                bool manifest = File.Exists(Path.Combine(directory.FullName, "dotnet-tools.json"));
                bool solution = File.Exists(Path.Combine(directory.FullName, "JJDevHub.slnx"));
                if (manifest && solution)
                {
                    return directory.FullName;
                }

                directory = directory.Parent;
            }

            throw new InvalidOperationException("Brak katalogu repozytorium.");
        }
    }
}