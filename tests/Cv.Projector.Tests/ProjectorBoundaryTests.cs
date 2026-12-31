using System.Reflection;

using Confluent.Kafka;

using Cv.Infrastructure.Read;
using Cv.Projector;

using Learning.Contracts;

using Microsoft.Extensions.Configuration;

using Shouldly;

namespace Cv.Projector.Tests
{
    public sealed class ProjectorBoundaryTests
    {
        [Fact]
        public void Projector_has_no_AddHttpClient()
        {
            string projector = Path.Combine(Root(), "src", "services", "Cv", "Cv.Projector");
            int files = 0;
            foreach (string file in Directory.EnumerateFiles(projector, "*", SearchOption.AllDirectories))
            {
                if (IsBuildOutput(file))
                {
                    continue;
                }

                string text = File.ReadAllText(file);
                text.ShouldNotContain("AddHttpClient");
                text.ShouldNotContain("HttpClient");
                files++;
            }

            files.ShouldBeGreaterThan(0);
        }

        [Fact]
        public void Projector_does_not_reference_learning_internals()
        {
            string?[] names = typeof(LearningIntegrationConsumer).Assembly.GetReferencedAssemblies().Select(name => name.Name).ToArray();

            names.ShouldNotContain("Learning.Domain");
            names.ShouldNotContain("Learning.Infrastructure");
            names.ShouldNotContain("Learning.Application");
            names.ShouldNotContain("Learning.Api");
        }

        [Fact]
        public void Projector_reads_only_cv_read()
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:cv-read"] = "Host=localhost;Database=cv_read",
                    ["Kafka:BootstrapServers"] = "localhost:9092",
                })
                .Build();

            ProjectorSettings settings = ProjectorSettings.Read(configuration);
            string root = Root();
            string program = File.ReadAllText(Path.Combine(root, "src", "services", "Cv", "Cv.Projector", "Program.cs"));
            string settingsSource = File.ReadAllText(Path.Combine(root, "src", "services", "Cv", "Cv.Projector", "ProjectorSettings.cs"));

            settings.ReadConnectionString.ShouldBe("Host=localhost;Database=cv_read");
            settings.BootstrapServers.ShouldBe("localhost:9092");
            settingsSource.ShouldContain("cv-read");
            settingsSource.ShouldNotContain("learning-read");
            settingsSource.ShouldNotContain("learning-write");
            program.ShouldNotContain("learning-read");
            program.ShouldNotContain("learning-write");
        }

        [Fact]
        public void Consumer_group_is_cv_learning()
        {
            ConsumerConfig config = CvConsumerConfig.Create("localhost:9092");
            string consumer = File.ReadAllText(Path.Combine(Root(), "src", "services", "Cv", "Cv.Projector", "LearningIntegrationConsumer.cs"));
            string program = File.ReadAllText(Path.Combine(Root(), "src", "services", "Cv", "Cv.Projector", "Program.cs"));

            config.GroupId.ShouldBe("cv-learning");
            config.ClientId.ShouldBe(CvReadSchema.ConsumerName);
            config.EnableAutoCommit.ShouldBe(false);
            config.EnableAutoOffsetStore.ShouldBe(false);
            config.AutoOffsetReset.ShouldBe(AutoOffsetReset.Earliest);
            config.PartitionAssignmentStrategy.ShouldBe(PartitionAssignmentStrategy.CooperativeSticky);
            config.AllowAutoCreateTopics.ShouldBe(false);
            CvReadSchema.ConsumerName.ShouldBe("cv-learning");
            KafkaTopics.Integration.ShouldBe("learning.integration");
            consumer.ShouldContain("Subscribe(KafkaTopics.Integration)");
            consumer.ShouldContain("Commit(record)");
            program.ShouldContain("CvConsumerConfig.Create");
        }

        [Fact]
        public void Section_consumer_uses_its_own_group()
        {
            ConsumerConfig config = CvConsumerConfig.Create("localhost:9092", CvReadSchema.SectionConsumerName);
            string consumer = File.ReadAllText(Path.Combine(Root(), "src", "services", "Cv", "Cv.Projector", "SectionConsumer.cs"));
            string program = File.ReadAllText(Path.Combine(Root(), "src", "services", "Cv", "Cv.Projector", "Program.cs"));

            config.GroupId.ShouldBe("cv-sections");
            config.ClientId.ShouldBe("cv-sections");
            CvReadSchema.SectionConsumerName.ShouldBe("cv-sections");
            consumer.ShouldContain("Subscribe(KafkaTopics.Sections)");
            consumer.ShouldContain("Commit(record)");
            program.ShouldContain("CvReadSchema.SectionConsumerName");
            program.ShouldNotContain("learning-read");
            program.ShouldNotContain("learning-write");
        }

        [Fact]
        public void App_host_wires_cv_projector_to_cv_read_only()
        {
            string appHost = File.ReadAllText(Path.Combine(Root(), "src", "apphost", "JJDevHub.AppHost", "AppHost.cs"));
            int start = appHost.IndexOf("Cv.Projector/Cv.Projector.csproj", StringComparison.Ordinal);
            int end = appHost.IndexOf("AddDotnetProject", start + 1, StringComparison.Ordinal);
            string window = appHost.Substring(start, end - start);

            start.ShouldBeGreaterThan(-1);
            end.ShouldBeGreaterThan(start);
            window.ShouldContain("cvRead");
            window.ShouldNotContain("learningRead");
            window.ShouldNotContain("learning-read");
            window.ShouldNotContain("learning_read");
            window.ShouldNotContain("learning-write");
            window.ShouldNotContain("learning_write");
        }

        private static bool IsBuildOutput(string file)
        {
            return file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                || file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal);
        }

        private static string Root()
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