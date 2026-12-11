using System.Reflection;

using JJDevHub.Shared.Kernel;

using Shouldly;

namespace JJDevHub.Shared.Kernel.Tests
{
    public sealed class EventNameTests
    {
        [Fact]
        public void For_returns_attribute_value()
        {
            string name = EventName.For<SampleFact>();

            name.ShouldBe("sample.fact-name.v1");
        }

        [Fact]
        public void For_without_attribute_throws()
        {
            Should.Throw<InvalidOperationException>(() => EventName.For<BareFact>());
        }

        [Fact]
        public void For_rejects_clr_name()
        {
            Should.Throw<InvalidOperationException>(() => EventName.For<ClrName>());
        }

        [Fact]
        public void For_rejects_uppercase()
        {
            Should.Throw<InvalidOperationException>(() => EventName.For<UpperName>());
        }

        [Fact]
        public void For_rejects_underscore()
        {
            Should.Throw<InvalidOperationException>(() => EventName.For<UnderscoreName>());
        }

        [Fact]
        public void For_rejects_name_without_version()
        {
            Should.Throw<InvalidOperationException>(() => EventName.For<MissingVersion>());
        }

        [Fact]
        public void For_rejects_v0()
        {
            Should.Throw<InvalidOperationException>(() => EventName.For<ZeroVersion>());
        }

        [Fact]
        public void Schema_version_reads_the_number_after_v()
        {
            EventName.SchemaVersion<SampleFact>().ShouldBe(1);
            EventName.SchemaVersion<TwelfthVersion>().ShouldBe(12);
        }

        [Fact]
        public void Kernel_does_not_reference_learning()
        {
            AssemblyName[] referenced = typeof(EventNameAttribute).Assembly.GetReferencedAssemblies();

            foreach (AssemblyName name in referenced)
            {
                if (name.Name is null)
                {
                    continue;
                }

                name.Name.StartsWith("Learning", StringComparison.Ordinal).ShouldBeFalse();
            }
        }

        [EventName("sample.fact-name.v1")]
        private sealed record SampleFact(string Slug);

        [EventName("sample.fact-name.v12")]
        private sealed record TwelfthVersion(string Slug);

        private sealed record BareFact(string Slug);

        [EventName("Learning.Contracts.LessonPublishedV1")]
        private sealed record ClrName(string Slug);

        [EventName("Sample.Fact-name.v1")]
        private sealed record UpperName(string Slug);

        [EventName("sample.fact_name.v1")]
        private sealed record UnderscoreName(string Slug);

        [EventName("sample.fact-name")]
        private sealed record MissingVersion(string Slug);

        [EventName("sample.fact-name.v0")]
        private sealed record ZeroVersion(string Slug);
    }
}