using JJDevHub.Shared.Kernel;

using Learning.Contracts;
using Learning.Contracts.Catalog;

using Shouldly;

namespace Learning.Contracts.Tests
{
    public sealed class LessonContractTests
    {
        [Fact]
        public void Lesson_published_event_name_is_stable_and_json_has_no_clr_name()
        {
            var lesson = new LessonPublishedV1("linq", "csharp", "LINQ", "LINQ", "public", 3, new DateTimeOffset(2026, 12, 10, 3, 4, 5, TimeSpan.Zero));

            string name = EventName.For<LessonPublishedV1>();
            string json = ContractJson.Serialize(lesson);
            LessonPublishedV1 restored = ContractJson.Deserialize<LessonPublishedV1>(json);

            name.ShouldBe("learning.lesson-published.v1");
            json.ShouldContain("\"slug\":\"linq\"");
            json.ShouldNotContain("Learning.Contracts");
            json.ShouldNotContain("AssemblyQualifiedName");
            restored.ShouldBe(lesson);
        }
    }
}