using System.Reflection;

using Confluent.Kafka;

using Contact.Infrastructure.Read;
using Contact.Projector;

using Microsoft.Extensions.Configuration;

using Shouldly;

namespace Contact.Projector.Tests
{
    public sealed class ProjectorBoundaryTests
    {
        [Fact]
        public void Consumer_group_is_contact_projector()
        {
            ConsumerConfig config = InquiryConsumer.CreateConfig("localhost:9092");

            config.GroupId.ShouldBe("contact-projector");
            config.GroupId.ShouldBe(ContactReadSchema.ProjectorConsumer);
            config.ClientId.ShouldBe(ContactReadSchema.ProjectorConsumer);
            config.EnableAutoCommit.ShouldBe(false);
            config.EnableAutoOffsetStore.ShouldBe(false);
            config.AutoOffsetReset.ShouldBe(AutoOffsetReset.Earliest);
            config.AllowAutoCreateTopics.ShouldBe(false);
        }

        [Fact]
        public void Projector_reads_only_contact_read()
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:contact-read"] = "Host=localhost;Database=contact_read",
                    ["Kafka:BootstrapServers"] = "localhost:9092",
                })
                .Build();
            ProjectorSettings settings = ProjectorSettings.Read(configuration);
            string program = File.ReadAllText(Path.Combine(Root(), "src", "services", "Contact", "Contact.Projector", "Program.cs"));
            string settingsSource = File.ReadAllText(Path.Combine(Root(), "src", "services", "Contact", "Contact.Projector", "ProjectorSettings.cs"));

            settings.ReadConnectionString.ShouldBe("Host=localhost;Database=contact_read");
            settings.BootstrapServers.ShouldBe("localhost:9092");
            settingsSource.ShouldContain("contact-read");
            settingsSource.ShouldNotContain("contact-write");
            program.ShouldContain("contact-read");
            program.ShouldNotContain("contact-write");
        }

        [Fact]
        public void Projector_does_not_reference_api_or_domain()
        {
            string?[] names = typeof(InquiryConsumer).Assembly.GetReferencedAssemblies().Select(static name => name.Name).ToArray();
            string project = File.ReadAllText(Path.Combine(Root(), "src", "services", "Contact", "Contact.Projector", "Contact.Projector.csproj"));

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
