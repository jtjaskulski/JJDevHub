using Shouldly;

namespace Cv.Application.Tests
{
    public sealed class CvSourceTests
    {
        [Fact]
        public void Sources_have_no_cv_class_learning_database_or_stream_delete()
        {
            string cv = Path.Combine(Root(), "src", "services", "Cv");

            File.Exists(Path.Combine(cv, "Cv.Domain", "Cv.cs")).ShouldBeFalse();
            foreach (string file in Directory.EnumerateFiles(cv, "*.*", SearchOption.AllDirectories))
            {
                string text = File.ReadAllText(file);
                text.ShouldNotContain("learning_write");
                text.ShouldNotContain("DELETE FROM stream_events");
            }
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