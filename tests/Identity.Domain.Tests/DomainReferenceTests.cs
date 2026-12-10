using System.Reflection;

using Identity.Domain;

using Shouldly;

namespace Identity.Domain.Tests
{
    public sealed class DomainReferenceTests
    {
        [Fact]
        public void Domain_assembly_has_no_framework_reference()
        {
            AssemblyName[] references = typeof(Account).Assembly.GetReferencedAssemblies();
            foreach (AssemblyName reference in references)
            {
                string name = reference.Name ?? "";
                name.Contains("EntityFramework", StringComparison.Ordinal).ShouldBeFalse();
                name.Contains("OpenIddict", StringComparison.Ordinal).ShouldBeFalse();
                name.Contains("Identity", StringComparison.Ordinal).ShouldBeFalse();
            }
        }

        [Fact]
        public void Domain_project_has_no_package_reference()
        {
            string? directory = AppContext.BaseDirectory;
            while (directory is not null && !File.Exists(Path.Combine(directory, "JJDevHub.slnx")))
            {
                directory = Directory.GetParent(directory)?.FullName;
            }

            directory.ShouldNotBeNull();
            string project = Path.Combine(directory, "src", "services", "Identity", "Identity.Domain", "Identity.Domain.csproj");
            string text = File.ReadAllText(project);
            text.Contains("PackageReference", StringComparison.Ordinal).ShouldBeFalse();
        }
    }
}