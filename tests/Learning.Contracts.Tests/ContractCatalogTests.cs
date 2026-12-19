using System.Reflection;

using JJDevHub.Shared.Kernel;

using Learning.Contracts;
using Learning.Contracts.Catalog;
using Learning.Contracts.Enrollment;
using Learning.Contracts.Integration;

using Shouldly;

namespace Learning.Contracts.Tests
{
    public sealed class ContractCatalogTests
    {
        private static readonly DateTimeOffset At = new(2026, 12, 10, 3, 4, 5, TimeSpan.Zero);

        [Fact]
        public void Every_record_name_matches_the_dictionary()
        {
            EventName.For<TechnologyPublishedV1>().ShouldBe("learning.technology-published.v1");
            EventName.SchemaVersion<TechnologyPublishedV1>().ShouldBe(1);
            EventName.For<CoursePublishedV1>().ShouldBe("learning.course-published.v1");
            EventName.SchemaVersion<CoursePublishedV1>().ShouldBe(1);
            EventName.For<LessonPublishedV1>().ShouldBe("learning.lesson-published.v1");
            EventName.SchemaVersion<LessonPublishedV1>().ShouldBe(1);
            EventName.For<LessonPublishedV2>().ShouldBe("learning.lesson-published.v2");
            EventName.SchemaVersion<LessonPublishedV2>().ShouldBe(2);
            EventName.For<LessonRevisedV1>().ShouldBe("learning.lesson-revised.v1");
            EventName.SchemaVersion<LessonRevisedV1>().ShouldBe(1);
            EventName.For<IntegrationStateV1>().ShouldBe("learning.integration-state.v1");
            EventName.SchemaVersion<IntegrationStateV1>().ShouldBe(1);
            EventName.For<EnrollmentConfirmedV1>().ShouldBe("learning.enrollment-confirmed.v1");
            EventName.SchemaVersion<EnrollmentConfirmedV1>().ShouldBe(1);
            EventName.For<EnrollmentRejectedV1>().ShouldBe("learning.enrollment-rejected.v1");
            EventName.SchemaVersion<EnrollmentRejectedV1>().ShouldBe(1);
            MessageHeaders.SchemaVersion.ShouldBe("schema-version");
        }

        [Fact]
        public void Every_record_roundtrips_with_camel_case_and_without_clr_name()
        {
            Roundtrip(new TechnologyPublishedV1("linq", "LINQ", "", "languages", At));
            Roundtrip(new CoursePublishedV1("csharp", "linq", "C#", "C sharp", "students", At));
            Roundtrip(new LessonPublishedV1("where", "csharp", "Where", "Where", "public", 4, At));
            Roundtrip(new LessonPublishedV2("where", "csharp", "Where", "Where", "public", 4, At, "core"));
            Roundtrip(new LessonPublishedV2("select", "csharp", "Select", "Select", "public", 5, At, null));
            Roundtrip(new LessonRevisedV1("where", "Where", "Where", "# where", "# where", "private", 5, At));
            Roundtrip(new IntegrationStateV1(IntegrationStateV1.TechnologyKind, "linq", "LINQ", "LINQ", false, At, 1));
        }

        [Fact]
        public void Lesson_json_writes_visibility_and_order_as_wire_values()
        {
            var lesson = new LessonPublishedV1("linq", "csharp", "LINQ", "LINQ", "public", 4, At);

            string json = ContractJson.Serialize(lesson);

            json.ShouldContain("\"courseSlug\":\"csharp\"");
            json.ShouldContain("\"visibility\":\"public\"");
            json.ShouldContain("\"order\":4");
            json.ShouldContain("\"occurredAt\":");
            json.ShouldNotContain("\"level\"");
            json.ShouldNotContain("\"order\":\"4\"");
            json.Contains("\"Visibility\"", StringComparison.Ordinal).ShouldBeFalse();
        }

        [Fact]
        public void Unknown_json_field_does_not_break_v1()
        {
            const string json = """{"slug":"linq","courseSlug":"csharp","titlePl":"LINQ","titleEn":"LINQ","visibility":"public","order":4,"level":"core"}""";

            LessonPublishedV1 restored = ContractJson.Deserialize<LessonPublishedV1>(json);

            restored.Slug.ShouldBe("linq");
            restored.CourseSlug.ShouldBe("csharp");
            restored.Order.ShouldBe(4);
            restored.Visibility.ShouldBe("public");
            restored.OccurredAt.ShouldBe(default);
        }

        [Fact]
        public void Context_includes_every_event_record()
        {
            string[] names = EventRecords().Select(type => type.Name).Order(StringComparer.Ordinal).ToArray();

            names.ShouldBe(
            [
                "CoursePublishedV1",
                "EnrollmentConfirmedV1",
                "EnrollmentRejectedV1",
                "IntegrationStateV1",
                "LessonPublishedV1",
                "LessonPublishedV2",
                "LessonRevisedV1",
                "TechnologyPublishedV1",
            ]);
            ContractJson.Serialize(new TechnologyPublishedV1("linq", "LINQ", "LINQ", "languages", At)).ShouldContain("\"slug\":\"linq\"");
            ContractJson.Serialize(new CoursePublishedV1("csharp", "linq", "C#", "C#", "public", At)).ShouldContain("\"technologySlug\":\"linq\"");
            ContractJson.Serialize(new LessonPublishedV1("where", "csharp", "Where", "Where", "public", 1, At)).ShouldContain("\"order\":1");
            ContractJson.Serialize(new LessonPublishedV2("where", "csharp", "Where", "Where", "public", 1, At, "extra")).ShouldContain("\"level\":\"extra\"");
            ContractJson.Serialize(new LessonRevisedV1("where", "Where", "Where", "a", "b", "private", 2, At)).ShouldContain("\"bodyPl\":\"a\"");
            ContractJson.Serialize(new IntegrationStateV1(IntegrationStateV1.CourseKind, "csharp", "C#", "C#", true, At, 1)).ShouldContain("\"deleted\":true");
            ContractJson.Serialize(new EnrollmentConfirmedV1(Guid.Empty, "student", At)).ShouldContain("\"subject\":\"student\"");
            EventName.For<EnrollmentConfirmedV1>().ShouldBe("learning.enrollment-confirmed.v1");
            EventName.For<EnrollmentRejectedV1>().ShouldBe("learning.enrollment-rejected.v1");
        }

        [Fact]
        public void Unknown_type_is_not_serialized()
        {
            Should.Throw<InvalidOperationException>(() => ContractJson.Serialize(new NotAContract("linq")));
        }

        [Fact]
        public void Object_overload_roundtrips_a_runtime_contract()
        {
            var lesson = new LessonPublishedV1("linq", "csharp", "LINQ", "LINQ", "public", 4, At);

            string json = ContractJson.Serialize((object)lesson);
            LessonPublishedV1 restored = ContractJson.Deserialize<LessonPublishedV1>(json);

            json.ShouldContain("\"slug\":\"linq\"");
            json.ShouldNotContain("Learning.Contracts");
            restored.ShouldBe(lesson);
        }

        [Fact]
        public void Object_overload_rejects_null_and_unknown_runtime_type()
        {
            Should.Throw<InvalidOperationException>(() => ContractJson.Serialize((object?)null));
            Should.Throw<InvalidOperationException>(() => ContractJson.Serialize((object)new NotAContract("linq")));
        }

        [Fact]
        public void Kafka_topics_include_enrollment()
        {
            FieldInfo[] fields = typeof(KafkaTopics).GetFields(BindingFlags.Public | BindingFlags.Static);
            string[] names = fields.Select(field => field.Name).Order(StringComparer.Ordinal).ToArray();

            names.ShouldBe(["Catalog", "Enrollment", "Integration"]);
            KafkaTopics.Catalog.ShouldBe("learning.catalog");
            KafkaTopics.Enrollment.ShouldBe("learning.enrollment");
            KafkaTopics.Integration.ShouldBe("learning.integration");
            EventName.For<LessonPublishedV1>().ShouldNotBe(KafkaTopics.Integration);
            EventName.For<IntegrationStateV1>().ShouldBe("learning.integration-state.v1");
        }

        [Fact]
        public void Message_headers_use_the_dictionary_names()
        {
            FieldInfo[] fields = typeof(MessageHeaders).GetFields(BindingFlags.Public | BindingFlags.Static);
            List<string> values = [];
            foreach (FieldInfo field in fields)
            {
                if (field.GetRawConstantValue() is string value)
                {
                    values.Add(value);
                }
            }

            values.Order(StringComparer.Ordinal).ShouldBe(
            [
                "correlation-id",
                "message-id",
                "message-type",
                "producer",
                "schema-version",
                "traceparent",
            ]);
        }

        [Fact]
        public void Integration_state_has_no_lesson_fields()
        {
            var technology = new IntegrationStateV1(IntegrationStateV1.TechnologyKind, "linq", "LINQ", "LINQ", false, At, 1);
            var course = new IntegrationStateV1(IntegrationStateV1.CourseKind, "csharp", "C#", "C#", true, At, 1);

            string technologyJson = ContractJson.Serialize(technology);
            string courseJson = ContractJson.Serialize(course);

            IntegrationStateV1.TechnologyKind.ShouldBe("technology");
            IntegrationStateV1.CourseKind.ShouldBe("course");
            technologyJson.ShouldContain("\"kind\":\"technology\"");
            technologyJson.ShouldContain("\"stateVersion\":1");
            courseJson.ShouldContain("\"kind\":\"course\"");
            courseJson.ShouldContain("\"deleted\":true");
            technologyJson.ShouldNotContain("body");
            technologyJson.ShouldNotContain("order");
            technologyJson.ShouldNotContain("courseSlug");
            courseJson.ShouldNotContain("body");
            courseJson.ShouldNotContain("order");
            courseJson.ShouldNotContain("courseSlug");
        }

        [Fact]
        public void Contracts_assembly_does_not_reference_learning_internals()
        {
            string?[] names = typeof(LessonPublishedV1).Assembly.GetReferencedAssemblies().Select(name => name.Name).ToArray();

            names.ShouldNotContain("Learning.Domain");
            names.ShouldNotContain("Learning.Application");
            names.ShouldNotContain("Learning.Infrastructure");
            names.ShouldNotContain("Learning.Api");
        }

        private static void Roundtrip<T>(T value)
            where T : class
        {
            string json = ContractJson.Serialize(value);
            json.ShouldContain("\"slug\":");
            json.ShouldNotContain("Learning.Contracts");
            json.ShouldNotContain("AssemblyQualifiedName");
            json.ShouldNotContain("$type");
            T restored = ContractJson.Deserialize<T>(json);
            restored.ShouldBe(value);
        }

        private static Type[] EventRecords()
        {
            return typeof(LessonPublishedV1).Assembly.GetTypes()
                .Where(type => type.IsPublic && type.GetCustomAttribute<EventNameAttribute>(inherit: false) is not null)
                .ToArray();
        }

        private sealed record NotAContract(string Slug);
    }
}