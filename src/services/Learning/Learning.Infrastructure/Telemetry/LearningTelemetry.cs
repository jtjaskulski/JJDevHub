using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Learning.Infrastructure.Telemetry
{
    public static class LearningTelemetry
    {
        public const string Name = "JJDevHub.Learning";

        public const string ProducerSpanName = "learning.outbox.publish";

        public const string ConsumerSpanName = "learning.catalog.consume";

        public const string LessonsPublishedName = "learning.lessons.published";

        public const string OutboxPublishedName = "learning.outbox.published";

        public const string ProjectionLagName = "learning.projection.lag.seconds";

        public const string MessagingSystem = "messaging.system";

        public const string MessagingDestination = "messaging.destination";

        public const string MessagingMessageId = "messaging.message.id";

        public const string KafkaSystem = "kafka";

        public const string KindTag = "kind";

        public const string ResultTag = "result";

        public const string ResultStored = "stored";

        public const string ResultDuplicate = "duplicate";

        public static readonly ActivitySource Source = new(Name);

        public static readonly Meter Meter = new(Name);

        public static readonly Counter<long> LessonsPublished = Meter.CreateCounter<long>(LessonsPublishedName);

        public static readonly Counter<long> OutboxPublished = Meter.CreateCounter<long>(OutboxPublishedName);

        public static readonly Histogram<double> ProjectionLag = Meter.CreateHistogram<double>(ProjectionLagName, unit: "s");

        public static string? ResolveTraceParent(string? requested)
        {
            string? current = Activity.Current?.Id;
            if (!string.IsNullOrWhiteSpace(current))
            {
                return current;
            }

            if (string.IsNullOrWhiteSpace(requested))
            {
                return null;
            }

            return requested;
        }

        public static void SetMessagingTags(Activity activity, string? topic, string? messageId)
        {
            activity.SetTag(MessagingSystem, KafkaSystem);
            if (!string.IsNullOrWhiteSpace(topic))
            {
                activity.SetTag(MessagingDestination, topic);
            }

            if (!string.IsNullOrWhiteSpace(messageId))
            {
                activity.SetTag(MessagingMessageId, messageId);
            }
        }
    }
}
