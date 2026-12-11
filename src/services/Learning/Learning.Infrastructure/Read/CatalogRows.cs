using System.Globalization;
using System.Text.Json;

using Confluent.Kafka;

using JJDevHub.Shared.Kernel;

using Learning.Contracts;
using Learning.Contracts.Catalog;
using Learning.Infrastructure.Messaging;

namespace Learning.Infrastructure.Read
{
    public static class CatalogRows
    {
        public static bool TryRead(
            Headers? headers,
            string? payload,
            out Guid messageId,
            out CatalogRow? row,
            out string reason)
        {
            messageId = Guid.Empty;
            row = null;
            string? idText = KafkaHeaderExtensions.Read(headers, MessageHeaders.MessageId);
            if (!Guid.TryParse(idText, out messageId) || messageId == Guid.Empty)
            {
                reason = "brak message-id";
                return false;
            }

            if (!TrySchemaVersion(headers, out int schemaVersion))
            {
                reason = "zła schema-version";
                return false;
            }

            string? type = KafkaHeaderExtensions.Read(headers, MessageHeaders.MessageType);
            if (string.IsNullOrWhiteSpace(type))
            {
                reason = "nieznany message-type";
                return false;
            }

            if (string.IsNullOrWhiteSpace(payload))
            {
                reason = "zły JSON";
                return false;
            }

            if (!IsPublishedLesson(type) && schemaVersion != 1)
            {
                reason = "zła schema-version";
                return false;
            }

            try
            {
                row = Map(type, payload, schemaVersion);
            }
            catch (UnknownSchemaException)
            {
                reason = "zła schema-version";
                return false;
            }
            catch (JsonException)
            {
                reason = "zły JSON";
                return false;
            }
            catch (InvalidOperationException)
            {
                reason = "zły JSON";
                return false;
            }

            if (row is null)
            {
                reason = "nieznany message-type";
                return false;
            }

            reason = "";
            return true;
        }

        private static bool TrySchemaVersion(Headers? headers, out int schemaVersion)
        {
            string? versionText = KafkaHeaderExtensions.Read(headers, MessageHeaders.SchemaVersion);
            if (!int.TryParse(versionText, NumberStyles.None, CultureInfo.InvariantCulture, out schemaVersion))
            {
                return false;
            }

            return schemaVersion >= 1;
        }

        private static CatalogRow? Map(string type, string payload, int schemaVersion)
        {
            if (type == EventName.For<TechnologyPublishedV1>())
            {
                TechnologyPublishedV1 technology = ContractJson.Deserialize<TechnologyPublishedV1>(payload);
                return Row(CatalogKinds.Technology, technology.Slug, payload, CatalogKinds.PublicVisibility, technology.OccurredAt);
            }

            if (type == EventName.For<CoursePublishedV1>())
            {
                CoursePublishedV1 course = ContractJson.Deserialize<CoursePublishedV1>(payload);
                return Row(CatalogKinds.Course, course.Slug, payload, course.Visibility, course.OccurredAt);
            }

            if (IsPublishedLesson(type))
            {
                return PublishedLesson(payload, schemaVersion);
            }

            if (type == EventName.For<LessonRevisedV1>())
            {
                LessonRevisedV1 lesson = ContractJson.Deserialize<LessonRevisedV1>(payload);
                return Row(CatalogKinds.Lesson, lesson.Slug, payload, lesson.Visibility, lesson.OccurredAt);
            }

            return null;
        }

        private static CatalogRow PublishedLesson(string payload, int schemaVersion)
        {
            LessonPublishedV2 lesson = LessonPublishedUpcaster.ToV2(payload, schemaVersion);
            return Row(
                CatalogKinds.Lesson,
                lesson.Slug,
                ContractJson.Serialize(lesson),
                lesson.Visibility,
                lesson.OccurredAt);
        }

        private static bool IsPublishedLesson(string type)
        {
            return type == EventName.For<LessonPublishedV1>() || type == EventName.For<LessonPublishedV2>();
        }

        private static CatalogRow Row(string kind, string slug, string payload, string visibility, DateTimeOffset occurredAt)
        {
            if (string.IsNullOrWhiteSpace(slug) || string.IsNullOrWhiteSpace(visibility))
            {
                throw new JsonException("Brak sluga albo widoczności.");
            }

            return new CatalogRow(kind, slug, payload, visibility, occurredAt, occurredAt == default);
        }
    }
}