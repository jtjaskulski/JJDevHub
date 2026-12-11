using System.Reflection;

using JJDevHub.Shared.Kernel;

using Shouldly;

namespace JJDevHub.Shared.Kernel.Tests
{
    public sealed class AggregateRootTests
    {
        [Fact]
        public void Replay_sets_version_to_count_and_drops_uncommitted()
        {
            var source = new SampleAggregate(Guid.CreateVersion7());
            source.Record(new SampleFact("one"));
            source.Record(new SampleFact("two"));

            var replayed = new SampleAggregate(source.Id);
            replayed.Record(new SampleFact("stale"));
            replayed.Replay(source.UncommittedEvents);

            replayed.Version.ShouldBe(2);
            replayed.UncommittedEvents.Count.ShouldBe(0);
            replayed.Label.ShouldBe("two");
            source.Version.ShouldBe(2);
            source.UncommittedEvents.Count.ShouldBe(2);
            source.Label.ShouldBe("two");
        }

        [Fact]
        public void Kernel_has_no_article_type()
        {
            Type[] types = typeof(AggregateRoot).Assembly.GetTypes();

            foreach (Type type in types)
            {
                type.Name.Equals("Article", StringComparison.Ordinal).ShouldBeFalse();
            }
        }

        [Fact]
        public void Kernel_does_not_reference_news()
        {
            AssemblyName[] referenced = typeof(AggregateRoot).Assembly.GetReferencedAssemblies();

            foreach (AssemblyName name in referenced)
            {
                if (name.Name is null)
                {
                    continue;
                }

                name.Name.StartsWith("News", StringComparison.Ordinal).ShouldBeFalse();
            }
        }

        [EventName("sample.recorded.v1")]
        private sealed record SampleFact(string Label) : IDomainEvent;

        private sealed class SampleAggregate : AggregateRoot
        {
            public SampleAggregate(Guid id)
                : base(id)
            {
                Label = "";
            }

            public string Label { get; private set; }

            public void Record(SampleFact fact)
            {
                Raise(fact);
            }

            protected override void Apply(IDomainEvent domainEvent)
            {
                if (domainEvent is not SampleFact fact)
                {
                    throw new InvalidOperationException(domainEvent.GetType().Name);
                }

                Label = fact.Label;
            }
        }
    }
}