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

            string? versionText = KafkaHeaderExtensions.Read(headers, MessageHeaders.SchemaVersion);
            if (!int.TryParse(versionText, NumberStyles.None, CultureInfo.InvariantCulture, out int schemaVersion) || schemaVersion != 1)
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

            try
            {
                row = Map(type, payload);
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

        private static CatalogRow? Map(string type, string payload)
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

            if (type == EventName.For<LessonPublishedV1>())
            {
                LessonPublishedV1 lesson = ContractJson.Deserialize<LessonPublishedV1>(payload);
                return Row(CatalogKinds.Lesson, lesson.Slug, payload, lesson.Visibility, lesson.OccurredAt);
            }

            if (type == EventName.For<LessonRevisedV1>())
            {
                LessonRevisedV1 lesson = ContractJson.Deserialize<LessonRevisedV1>(payload);
                return Row(CatalogKinds.Lesson, lesson.Slug, payload, lesson.Visibility, lesson.OccurredAt);
            }

            return null;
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