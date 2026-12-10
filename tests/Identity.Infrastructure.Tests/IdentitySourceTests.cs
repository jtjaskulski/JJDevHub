using System.Reflection;

using Identity.Application;

using Shouldly;

namespace Identity.Infrastructure.Tests
{
    public sealed class IdentitySourceTests
    {
        [Fact]
        public void Program_files_do_not_call_user_jwts()
        {
            foreach (string file in Files("*.cs"))
            {
                if (!file.EndsWith(Path.DirectorySeparatorChar + "Program.cs", StringComparison.Ordinal))
                {
                    continue;
                }

                string text = File.ReadAllText(file);
                text.Contains("user-jwts", StringComparison.Ordinal).ShouldBeFalse();
            }
        }

        [Fact]
        public void Repository_has_no_private_key_material()
        {
            string pkcs8 = "BEGIN " + "PRIVATE KEY";
            string rsa = "BEGIN RSA " + "PRIVATE KEY";
            foreach (string file in Files("*"))
            {
                if (!LooksText(file))
                {
                    continue;
                }

                string text = File.ReadAllText(file);
                text.Contains(pkcs8, StringComparison.Ordinal).ShouldBeFalse();
                text.Contains(rsa, StringComparison.Ordinal).ShouldBeFalse();
            }
        }

        [Fact]
        public void Application_assembly_does_not_reference_openiddict()
        {
            foreach (AssemblyName reference in typeof(IdentityApplication).Assembly.GetReferencedAssemblies())
            {
                string name = reference.Name ?? "";
                name.Contains("OpenIddict", StringComparison.Ordinal).ShouldBeFalse();
            }
        }

        private static IEnumerable<string> Files(string pattern)
        {
            string root = RepositoryRoot();
            var pending = new Stack<string>();
            pending.Push(root);
            while (pending.Count > 0)
            {
                string directory = pending.Pop();
                foreach (string child in Directory.EnumerateDirectories(directory))
                {
                    if (Skip(Path.GetFileName(child)))
                    {
                        continue;
                    }

                    pending.Push(child);
                }

                foreach (string file in Directory.EnumerateFiles(directory, pattern))
                {
                    yield return file;
                }
            }
        }

        private static bool Skip(string name)
        {
            return name is "bin" or "obj" or ".git" or "node_modules" or "aspire-output" or ".vs" or ".idea" or "dist" or "coverage" or ".pnpm-store";
        }

        private static bool LooksText(string file)
        {
            string extension = Path.GetExtension(file);
            return extension is ".cs" or ".json" or ".md" or ".props" or ".csproj" or ".yml" or ".yaml" or ".txt" or ".sh" or ".sql" or ".example" or "";
        }

        private static string RepositoryRoot()
        {
            string? directory = AppContext.BaseDirectory;
            while (directory is not null && !File.Exists(Path.Combine(directory, "JJDevHub.slnx")))
            {
                directory = Directory.GetParent(directory)?.FullName;
            }

            if (directory is null)
            {
                throw new InvalidOperationException("Brak korzenia repozytorium.");
            }

            return directory;
        }
    }
}