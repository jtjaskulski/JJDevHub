using System.Globalization;
using System.Text;

using Confluent.Kafka;

using JJDevHub.Shared.Kernel;

using Learning.Contracts;
using Learning.Contracts.Catalog;
using Learning.Infrastructure.Read;

using Shouldly;

namespace Learning.Infrastructure.Tests
{
    public sealed class LessonPublishedRowsTests
    {
        private static readonly DateTimeOffset At = new(2026, 12, 10, 3, 4, 5, TimeSpan.Zero);

        [Fact]
        public void V1_payload_becomes_a_document_with_null_level()
        {
            string payload = ContractJson.Serialize(new LessonPublishedV1("stara", "basics", "Stara", "Old", "public", 1, At));
            Guid messageId = Guid.CreateVersion7();

            bool read = CatalogRows.TryRead(
                Headers(messageId, EventName.For<LessonPublishedV1>(), 1),
                payload,
                out Guid id,
                out CatalogRow? row,
                out string reason);

            read.ShouldBeTrue();
            reason.ShouldBe("");
            id.ShouldBe(messageId);
            row.ShouldNotBeNull();
            row.Kind.ShouldBe(CatalogKinds.Lesson);
            row.Slug.ShouldBe("stara");
            LessonPublishedV2 stored = ContractJson.Deserialize<LessonPublishedV2>(row.Payload);
            stored.ShouldBe(new LessonPublishedV2("stara", "basics", "Stara", "Old", "public", 1, At, null));
            row.Payload.ShouldNotContain("\"level\":\"core\"");
        }

        [Fact]
        public void V1_payload_drops_a_smuggled_level()
        {
            const string payload = """{"slug":"stara","courseSlug":"basics","titlePl":"Stara","titleEn":"Old","visibility":"public","order":1,"level":"core"}""";

            bool read = CatalogRows.TryRead(
                Headers(Guid.CreateVersion7(), EventName.For<LessonPublishedV1>(), 1),
                payload,
                out _,
                out CatalogRow? row,
                out string reason);

            read.ShouldBeTrue();
            reason.ShouldBe("");
            row.ShouldNotBeNull();
            ContractJson.Deserialize<LessonPublishedV2>(row.Payload).Level.ShouldBeNull();
            row.Payload.ShouldNotContain("core");
        }

        [Fact]
        public void V2_payload_keeps_level_on_the_document()
        {
            string payload = ContractJson.Serialize(new LessonPublishedV2("nowa", "basics", "Nowa", "New", "students", 2, At, "extra"));

            bool read = CatalogRows.TryRead(
                Headers(Guid.CreateVersion7(), EventName.For<LessonPublishedV2>(), 2),
                payload,
                out _,
                out CatalogRow? row,
                out string reason);

            read.ShouldBeTrue();
            reason.ShouldBe("");
            row.ShouldNotBeNull();
            row.Visibility.ShouldBe("students");
            ContractJson.Deserialize<LessonPublishedV2>(row.Payload).Level.ShouldBe("extra");
        }

        [Fact]
        public void Schema_version_99_is_rejected_for_a_lesson()
        {
            bool read = CatalogRows.TryRead(
                Headers(Guid.CreateVersion7(), EventName.For<LessonPublishedV1>(), 99),
                "{",
                out _,
                out CatalogRow? row,
                out string reason);

            read.ShouldBeFalse();
            row.ShouldBeNull();
            reason.ShouldBe("zła schema-version");
        }

        [Fact]
        public void Broken_lesson_json_is_rejected()
        {
            bool read = CatalogRows.TryRead(
                Headers(Guid.CreateVersion7(), EventName.For<LessonPublishedV2>(), 2),
                "{",
                out _,
                out CatalogRow? row,
                out string reason);

            read.ShouldBeFalse();
            row.ShouldBeNull();
            reason.ShouldBe("zły JSON");
        }

        [Fact]
        public void Course_schema_version_two_is_still_rejected()
        {
            string payload = ContractJson.Serialize(new CoursePublishedV1("basics", "dotnet", "Podstawy", "Basics", "public", At));

            bool read = CatalogRows.TryRead(
                Headers(Guid.CreateVersion7(), EventName.For<CoursePublishedV1>(), 2),
                payload,
                out _,
                out CatalogRow? row,
                out string reason);

            read.ShouldBeFalse();
            row.ShouldBeNull();
            reason.ShouldBe("zła schema-version");
        }

        [Fact]
        public void Lesson_revised_schema_version_two_is_still_rejected()
        {
            string payload = ContractJson.Serialize(new LessonRevisedV1("stara", "Nowa", "New", "# Nowe", "# New", "public", 2, At));

            bool read = CatalogRows.TryRead(
                Headers(Guid.CreateVersion7(), EventName.For<LessonRevisedV1>(), 2),
                payload,
                out _,
                out CatalogRow? row,
                out string reason);

            read.ShouldBeFalse();
            row.ShouldBeNull();
            reason.ShouldBe("zła schema-version");
        }

        [Fact]
        public void Technology_schema_version_one_still_reads()
        {
            string payload = ContractJson.Serialize(new TechnologyPublishedV1("dotnet", "C#", "C#", "languages", At));

            bool read = CatalogRows.TryRead(
                Headers(Guid.CreateVersion7(), EventName.For<TechnologyPublishedV1>(), 1),
                payload,
                out _,
                out CatalogRow? row,
                out string reason);

            read.ShouldBeTrue();
            reason.ShouldBe("");
            row.ShouldNotBeNull();
            row.Kind.ShouldBe(CatalogKinds.Technology);
            row.Payload.ShouldBe(payload);
        }

        private static Headers Headers(Guid messageId, string type, int schemaVersion)
        {
            var headers = new Headers();
            headers.Add(MessageHeaders.MessageId, Encoding.UTF8.GetBytes(messageId.ToString("D")));
            headers.Add(MessageHeaders.MessageType, Encoding.UTF8.GetBytes(type));
            headers.Add(MessageHeaders.SchemaVersion, Encoding.UTF8.GetBytes(schemaVersion.ToString(CultureInfo.InvariantCulture)));
            return headers;
        }
    }
}