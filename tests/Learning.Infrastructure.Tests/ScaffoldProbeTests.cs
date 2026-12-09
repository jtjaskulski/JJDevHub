using System.Diagnostics;

using Learning.Infrastructure.Persistence;

using Shouldly;

namespace Learning.Infrastructure.Tests
{
    public sealed class ScaffoldProbeTests
    {
        [Fact]
        [Trait("Category", "Integration")]
        public async Task Scaffold_probe_writes_lesson_then_deletes()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningPostgres.Running postgres = await LearningPostgres.StartAsync(cancellationToken);
            await LearningPostgres.MigrateAsync(postgres.Write, cancellationToken);
            string root = LearningPostgres.RepositoryRoot();
            string project = Path.Combine(
                root,
                "src",
                "services",
                "Learning",
                "Learning.Infrastructure",
                "Learning.Infrastructure.csproj");
            string infrastructure = Path.GetDirectoryName(project) ?? throw new InvalidOperationException("Brak projektu.");
            byte[] projectBefore = await File.ReadAllBytesAsync(project, cancellationToken);
            List<string> sourcesBefore = SourceFiles(infrastructure);
            string output = Path.Combine(Path.GetTempPath(), "jjdevhub-scaffold-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(output);
            try
            {
                int exitCode = await ScaffoldAsync(root, project, postgres.Write, output, cancellationToken);
                exitCode.ShouldBe(0);
                bool mentionsLesson = false;
                foreach (string file in Directory.GetFiles(output, "*.cs", SearchOption.AllDirectories))
                {
                    string content = await File.ReadAllTextAsync(file, cancellationToken);
                    if (content.Contains("lesson", StringComparison.OrdinalIgnoreCase))
                    {
                        mentionsLesson = true;
                        break;
                    }
                }

                mentionsLesson.ShouldBeTrue();
            }
            finally
            {
                if (Directory.Exists(output))
                {
                    Directory.Delete(output, recursive: true);
                }
            }

            Directory.Exists(output).ShouldBeFalse();
            byte[] projectAfter = await File.ReadAllBytesAsync(project, cancellationToken);
            projectAfter.SequenceEqual(projectBefore).ShouldBeTrue();
            List<string> sourcesAfter = SourceFiles(infrastructure);
            sourcesAfter.SequenceEqual(sourcesBefore).ShouldBeTrue();
            typeof(LearningDbContext).Assembly.GetTypes().Any(type => type.Name == "ProbeNode").ShouldBeFalse();
        }

        private static async Task<int> ScaffoldAsync(
            string root,
            string project,
            string connectionString,
            string output,
            CancellationToken cancellationToken)
        {
            var start = new ProcessStartInfo
            {
                FileName = "dotnet",
                WorkingDirectory = root,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            start.ArgumentList.Add("tool");
            start.ArgumentList.Add("run");
            start.ArgumentList.Add("dotnet-ef");
            start.ArgumentList.Add("--");
            start.ArgumentList.Add("dbcontext");
            start.ArgumentList.Add("scaffold");
            start.ArgumentList.Add(connectionString);
            start.ArgumentList.Add("Npgsql.EntityFrameworkCore.PostgreSQL");
            start.ArgumentList.Add("--project");
            start.ArgumentList.Add(project);
            start.ArgumentList.Add("--startup-project");
            start.ArgumentList.Add(project);
            start.ArgumentList.Add("--table");
            start.ArgumentList.Add("lessons");
            start.ArgumentList.Add("--output-dir");
            start.ArgumentList.Add(output);
            start.ArgumentList.Add("--context-dir");
            start.ArgumentList.Add(output);
            start.ArgumentList.Add("--context");
            start.ArgumentList.Add("ScaffoldedLessons");
            start.ArgumentList.Add("--namespace");
            start.ArgumentList.Add("ScaffoldProbe");
            start.ArgumentList.Add("--context-namespace");
            start.ArgumentList.Add("ScaffoldProbe");
            start.ArgumentList.Add("--no-onconfiguring");
            start.ArgumentList.Add("--force");
            using Process process = Process.Start(start) ?? throw new InvalidOperationException("Brak procesu scaffoldu.");
            Task<string> outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            Task<string> errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);
            string error = await errorTask;
            await outputTask;
            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException("Scaffold zakończył się kodem " + process.ExitCode + ". " + error);
            }

            return process.ExitCode;
        }

        private static List<string> SourceFiles(string projectDirectory)
        {
            var files = new List<string>();
            foreach (string file in Directory.GetFiles(projectDirectory, "*.cs", SearchOption.AllDirectories))
            {
                if (file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                    || file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
                {
                    continue;
                }

                files.Add(file);
            }

            files.Sort(StringComparer.Ordinal);
            return files;
        }
    }
}