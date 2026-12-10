using Shouldly;

namespace Learning.Relay.Tests
{
    public sealed class RelaySourceTests
    {
        [Fact]
        public void Loop_source_has_no_sleep_or_lock()
        {
            string root = Root();
            string[] relative =
            [
                Path.Combine("src", "services", "Learning", "Learning.Relay", "OutboxPublisher.cs"),
                Path.Combine("src", "services", "Learning", "Learning.Relay", "Program.cs"),
                Path.Combine("src", "services", "Learning", "Learning.Infrastructure", "Adapters", "PostgresOutboxReader.cs"),
                Path.Combine("src", "services", "Learning", "Learning.Infrastructure", "Adapters", "PostgresOutboxBatch.cs"),
            ];
            foreach (string path in relative)
            {
                string source = File.ReadAllText(Path.Combine(root, path));
                source.ShouldNotContain("Thread.Sleep");
                source.ShouldNotContain("lock (");
                source.ShouldNotContain("lock(");
            }
        }

        [Fact]
        public void Relay_does_not_read_the_read_database()
        {
            string relay = Path.Combine(Root(), "src", "services", "Learning", "Learning.Relay");
            foreach (string path in Directory.EnumerateFiles(relay, "*.cs", SearchOption.AllDirectories))
            {
                string source = File.ReadAllText(path);
                source.ShouldNotContain("learning_read");
                source.ShouldNotContain("learning-read");
            }
        }

        private static string Root()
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