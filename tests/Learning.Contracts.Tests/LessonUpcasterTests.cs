using System.Reflection;
using System.Text.Json;

using JJDevHub.Shared.Kernel;

using Learning.Contracts;
using Learning.Contracts.Catalog;

using Shouldly;

namespace Learning.Contracts.Tests
{
    public sealed class LessonUpcasterTests
    {
        private static readonly DateTimeOffset At = new(2026, 12, 10, 3, 4, 5, TimeSpan.Zero);

        [Fact]
        public void V1_bytes_become_v2_with_null_level()
        {
            var source = new LessonPublishedV1("linq", "csharp", "LINQ", "LINQ", "public", 4, At);
            string json = ContractJson.Serialize(source);

            LessonPublishedV2 restored = LessonPublishedUpcaster.ToV2(json, 1);

            json.ShouldNotContain("\"level\"");
            restored.ShouldBe(new LessonPublishedV2("linq", "csharp", "LINQ", "LINQ", "public", 4, At, null));
        }

        [Fact]
        public void V2_bytes_keep_level()
        {
            var source = new LessonPublishedV2("linq", "csharp", "LINQ", "LINQ", "students", 3, At, "core");
            string json = ContractJson.Serialize(source);

            LessonPublishedV2 restored = LessonPublishedUpcaster.ToV2(json, 2);

            restored.ShouldBe(source);
        }

        [Fact]
        public void Schema_version_99_throws()
        {
            string json = ContractJson.Serialize(new LessonPublishedV1("linq", "csharp", "LINQ", "LINQ", "public", 1, At));

            UnknownSchemaException exception = Should.Throw<UnknownSchemaException>(() => LessonPublishedUpcaster.ToV2(json, 99));

            exception.SchemaVersion.ShouldBe(99);
        }

        [Fact]
        public void V1_bytes_with_level_field_still_have_null_level()
        {
            const string json = """{"slug":"linq","courseSlug":"csharp","titlePl":"LINQ","titleEn":"LINQ","visibility":"public","order":4,"level":"core","occurredAt":"2026-12-10T03:04:05+00:00"}""";

            LessonPublishedV2 restored = LessonPublishedUpcaster.ToV2(json, 1);

            restored.Level.ShouldBeNull();
            restored.Slug.ShouldBe("linq");
            restored.Order.ShouldBe(4);
        }

        [Fact]
        public void Known_levels_stay_on_v2()
        {
            LessonPublishedV2 intro = Roundtrip("intro");
            LessonPublishedV2 core = Roundtrip("core");
            LessonPublishedV2 extra = Roundtrip("extra");

            intro.Level.ShouldBe("intro");
            core.Level.ShouldBe("core");
            extra.Level.ShouldBe("extra");
        }

        [Fact]
        public void Null_level_is_not_rewritten_to_intro()
        {
            var source = new LessonPublishedV2("linq", "csharp", "LINQ", "LINQ", "public", 1, At, null);
            string json = ContractJson.Serialize(source);

            LessonPublishedV2 restored = LessonPublishedUpcaster.ToV2(json, 2);

            restored.Level.ShouldBeNull();
            json.ShouldContain("\"level\":null");
        }

        [Fact]
        public void Schema_version_99_does_not_read_broken_json()
        {
            UnknownSchemaException exception = Should.Throw<UnknownSchemaException>(() => LessonPublishedUpcaster.ToV2("{", 99));

            exception.SchemaVersion.ShouldBe(99);
        }

        [Fact]
        public void Broken_v2_json_is_not_an_unknown_schema()
        {
            Should.Throw<JsonException>(() => LessonPublishedUpcaster.ToV2("{", 2));
        }

        [Fact]
        public void Other_schema_versions_throw()
        {
            string json = ContractJson.Serialize(new LessonPublishedV1("linq", "csharp", "LINQ", "LINQ", "public", 1, At));

            Should.Throw<UnknownSchemaException>(() => LessonPublishedUpcaster.ToV2(json, 0)).SchemaVersion.ShouldBe(0);
            Should.Throw<UnknownSchemaException>(() => LessonPublishedUpcaster.ToV2(json, 3)).SchemaVersion.ShouldBe(3);
        }

        [Fact]
        public void V1_type_stays_and_v2_is_a_new_name()
        {
            EventName.For<LessonPublishedV1>().ShouldBe("learning.lesson-published.v1");
            EventName.For<LessonPublishedV2>().ShouldBe("learning.lesson-published.v2");
            EventName.SchemaVersion<LessonPublishedV1>().ShouldBe(1);
            EventName.SchemaVersion<LessonPublishedV2>().ShouldBe(2);
            typeof(LessonPublishedV1).Assembly.ShouldBe(typeof(LessonPublishedUpcaster).Assembly);
            typeof(UnknownSchemaException).Assembly.ShouldBe(typeof(LessonPublishedV1).Assembly);
        }

        [Fact]
        public void Upcaster_assembly_does_not_reference_kafka()
        {
            string?[] names = typeof(LessonPublishedUpcaster).Assembly.GetReferencedAssemblies().Select(name => name.Name).ToArray();

            names.ShouldNotContain("Confluent.Kafka");
            names.ShouldNotContain("Learning.Projector");
        }

        private static LessonPublishedV2 Roundtrip(string level)
        {
            var source = new LessonPublishedV2("linq", "csharp", "LINQ", "LINQ", "public", 1, At, level);
            return LessonPublishedUpcaster.ToV2(ContractJson.Serialize(source), 2);
        }
    }
}