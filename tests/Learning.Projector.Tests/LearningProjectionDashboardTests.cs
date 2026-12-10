using Shouldly;

namespace Learning.Projector.Tests
{
    public sealed class LearningProjectionDashboardTests
    {
        [Fact]
        public void Learning_projection_dashboard_has_no_slug()
        {
            string root = RepositoryRoot();
            string dashboard = File.ReadAllText(Path.Combine(root, "deploy", "grafana", "learning-projection.json"));
            string settings = File.ReadAllText(Path.Combine(root, "src", "apphost", "JJDevHub.AppHost", "appsettings.json"));

            dashboard.ShouldContain("learning_projection_lag_seconds_bucket");
            dashboard.ShouldContain("learning_lessons_published_total");
            dashboard.ShouldContain("learning_outbox_published_total");
            dashboard.ShouldNotContain("slug");
            settings.ShouldContain("learning-projection.json");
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
