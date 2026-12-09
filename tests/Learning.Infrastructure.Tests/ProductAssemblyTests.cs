using Learning.Infrastructure.Persistence;

using Shouldly;

namespace Learning.Infrastructure.Tests
{
    public sealed class ProductAssemblyTests
    {
        [Fact]
        public void Product_assembly_has_no_probe_types()
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (Type type in typeof(LearningDbContext).Assembly.GetTypes())
            {
                names.Add(type.Name);
            }

            names.Contains("ProbeNode").ShouldBeFalse();
            names.Contains("ProbeCourse").ShouldBeFalse();
            names.Contains("ProbeArticle").ShouldBeFalse();
        }
    }
}