using System.Reflection;

using JJDevHub.EventStore;
using JJDevHub.EventStore.Postgres;

using Shouldly;

namespace JJDevHub.EventStore.Tests
{
    public sealed class EventStoreReferenceTests
    {
        [Fact]
        public void Event_store_does_not_reference_news_or_cv()
        {
            Reject(typeof(IEventStore).Assembly, allowNpgsql: false);
            Reject(typeof(PostgresEventStore).Assembly, allowNpgsql: true);
        }

        private static void Reject(Assembly assembly, bool allowNpgsql)
        {
            foreach (AssemblyName reference in assembly.GetReferencedAssemblies())
            {
                string name = reference.Name ?? "";
                name.Contains("News", StringComparison.Ordinal).ShouldBeFalse();
                name.Contains("Cv", StringComparison.Ordinal).ShouldBeFalse();
                if (allowNpgsql)
                {
                    continue;
                }

                name.Contains("Npgsql", StringComparison.Ordinal).ShouldBeFalse();
                name.Contains("EventStore.Postgres", StringComparison.Ordinal).ShouldBeFalse();
            }
        }
    }
}