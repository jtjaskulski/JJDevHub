using System.Reflection;

using Confluent.Kafka;

using Contact.Push;

using Microsoft.Extensions.Configuration;

using Shouldly;

namespace Contact.Push.Tests
{
    public sealed class PushBoundaryTests
    {
        [Fact]
        public void Consumer_group_is_contact_push()
        {
            ConsumerConfig config = PushConsumer.CreateConfig("localhost:9092");

            config.GroupId.ShouldBe("contact-push");
            config.GroupId.ShouldBe(PushConsumer.Group);
            config.ClientId.ShouldBe(PushConsumer.Group);
            config.EnableAutoCommit.ShouldBe(false);
            config.EnableAutoOffsetStore.ShouldBe(false);
            config.AutoOffsetReset.ShouldBe(AutoOffsetReset.Earliest);
            config.AllowAutoCreateTopics.ShouldBe(false);
        }

        [Fact]
        public void Push_reads_only_contact_write()
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:contact-write"] = "Host=localhost;Database=contact_write",
                    ["Kafka:BootstrapServers"] = "localhost:9092",
                })
                .Build();
            PushHostSettings settings = PushHostSettings.Read(configuration);
            string program = File.ReadAllText(Path.Combine(Root(), "src", "services", "Contact", "Contact.Push", "Program.cs"));
            string settingsSource = File.ReadAllText(Path.Combine(Root(), "src", "services", "Contact", "Contact.Push", "PushHostSettings.cs"));

            settings.WriteConnectionString.ShouldBe("Host=localhost;Database=contact_write");
            settings.BootstrapServers.ShouldBe("localhost:9092");
            settings.Enabled.ShouldBeFalse();
            settingsSource.ShouldContain("contact-write");
            settingsSource.ShouldNotContain("contact-read");
            program.ShouldContain("contact-write");
            program.ShouldNotContain("contact-read");
        }

        [Fact]
        public void Push_does_not_reference_api()
        {
            string?[] names = typeof(PushConsumer).Assembly.GetReferencedAssemblies().Select(static name => name.Name).ToArray();
            string project = File.ReadAllText(Path.Combine(Root(), "src", "services", "Contact", "Contact.Push", "Contact.Push.csproj"));

            names.ShouldNotContain("Contact.Api");
            names.ShouldNotContain("Contact.Domain");
            project.ShouldNotContain("Contact.Api");
            project.ShouldNotContain("Contact.Domain");
        }

        private static string Root()
        {
            DirectoryInfo? directory = new(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "JJDevHub.slnx")))
            {
                directory = directory.Parent;
            }

            if (directory is null)
            {
                throw new InvalidOperationException("Brak JJDevHub.slnx.");
            }

            return directory.FullName;
        }
    }
}