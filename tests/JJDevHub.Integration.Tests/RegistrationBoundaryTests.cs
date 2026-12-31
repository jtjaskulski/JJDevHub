using Shouldly;

namespace JJDevHub.Integration.Tests
{
    [Collection(nameof(IntegrationCollection))]
    public sealed class RegistrationBoundaryTests
    {
        [Fact]
        public void Services_do_not_reference_each_other()
        {
            string root = RepositoryRoot();
            foreach (string project in Projects(root, "Identity"))
            {
                string text = File.ReadAllText(project);
                text.Contains("Learning", StringComparison.Ordinal).ShouldBeFalse();
            }

            foreach (string project in Projects(root, "Learning"))
            {
                string text = File.ReadAllText(project);
                text.Contains("Identity", StringComparison.Ordinal).ShouldBeFalse();
            }
        }

        [Fact]
        public void Identity_relay_uses_only_identity_write()
        {
            string appHost = File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "apphost", "JJDevHub.AppHost", "AppHost.cs"));
            int index = appHost.IndexOf("Identity.Relay/Identity.Relay.csproj", StringComparison.Ordinal);
            index.ShouldBeGreaterThan(-1);
            string window = appHost.Substring(index, 420);
            window.ShouldContain("identityWrite");
            window.ShouldNotContain("learningWrite");
            window.ShouldNotContain("learning-write");
        }

        private static IEnumerable<string> Projects(string root, string service)
        {
            string directory = Path.Combine(root, "src", "services", service);
            return Directory.GetFiles(directory, "*.csproj", SearchOption.AllDirectories);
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