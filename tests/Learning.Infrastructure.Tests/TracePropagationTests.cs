using System.Diagnostics;

using Confluent.Kafka;

using JJDevHub.Shared.Kernel;

using Learning.Application.Ports;
using Learning.Contracts;
using Learning.Contracts.Catalog;
using Learning.Infrastructure.Adapters;
using Learning.Infrastructure.Messaging;
using Learning.Infrastructure.Persistence;
using Learning.Infrastructure.Persistence.Rows;
using Learning.Infrastructure.Telemetry;

using Microsoft.EntityFrameworkCore;

using Shouldly;

namespace Learning.Infrastructure.Tests
{
    [Collection(LearningTelemetryCollection.Name)]
    public sealed class TracePropagationTests
    {
        [Fact]
        public void Traceparent_roundtrip_keeps_trace_id()
        {
            using ActivityListener listener = Listen();
            using Activity parent = StartParent();
            var carrier = new Dictionary<string, string>(StringComparer.Ordinal);
            KafkaTracePropagation.Inject(carrier, parent);
            ActivityTraceId traceId = parent.TraceId;
            ActivitySpanId spanId = parent.SpanId;
            parent.Stop();
            ActivityContext extracted = KafkaTracePropagation.Extract(carrier);

            using Activity? child = LearningTelemetry.Source.StartActivity(
                LearningTelemetry.ConsumerSpanName,
                ActivityKind.Consumer,
                extracted);

            child.ShouldNotBeNull();
            child.TraceId.ShouldBe(traceId);
            child.ParentSpanId.ShouldBe(spanId);
        }

        [Fact]
        public void Missing_traceparent_extracts_empty_context()
        {
            var carrier = new Dictionary<string, string>(StringComparer.Ordinal);

            ActivityContext extracted = KafkaTracePropagation.Extract(carrier);

            extracted.TraceId.ShouldBe(default(ActivityTraceId));
        }

        [Fact]
        public void Garbage_traceparent_is_not_copied()
        {
            var headers = new Dictionary<string, string>(StringComparer.Ordinal);

            KafkaTracePropagation.Copy("not-a-trace", headers);

            headers.ShouldBeEmpty();
        }

        [Fact]
        public void Header_roundtrip_keeps_trace_id_apart_from_correlation()
        {
            using Activity parent = StartParent();
            string? stored = parent.Id;
            stored.ShouldNotBeNullOrWhiteSpace();
            Headers headers = KafkaHeaderExtensions.Create(Delivery(stored, "person-correlation"));
            string? traceparent = KafkaHeaderExtensions.Read(headers, MessageHeaders.TraceParent);
            string? correlation = KafkaHeaderExtensions.Read(headers, MessageHeaders.CorrelationId);
            traceparent.ShouldNotBeNullOrWhiteSpace();
            var carrier = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [MessageHeaders.TraceParent] = traceparent,
            };

            ActivityContext extracted = KafkaTracePropagation.Extract(carrier);

            correlation.ShouldBe("person-correlation");
            traceparent.ShouldNotContain("person-correlation");
            extracted.TraceId.ShouldBe(parent.TraceId);
        }

        [Fact]
        public async Task Current_activity_is_stored_and_correlation_stays()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var options = new DbContextOptionsBuilder<LearningDbContext>()
                .UseNpgsql("Host=127.0.0.1;Database=none")
                .Options;
            await using var context = new LearningDbContext(options);
            var outbox = new EfOutbox(context);
            using Activity activity = StartParent();
            string? traceParent = activity.Id;
            traceParent.ShouldNotBeNullOrWhiteSpace();
            DateTimeOffset occurredAt = new(2026, 12, 10, 3, 4, 5, TimeSpan.Zero);

            await outbox.EnqueueAsync(
                new OutboxMessage(
                    Guid.CreateVersion7(),
                    KafkaTopics.Catalog,
                    "linq",
                    EventName.For<CoursePublishedV1>(),
                    1,
                    new CoursePublishedV1("linq", "dotnet", "Linq", "Linq", "public", occurredAt),
                    "person-correlation",
                    "requested-trace",
                    occurredAt),
                cancellationToken);

            OutboxRow row = context.ChangeTracker.Entries<OutboxRow>().Single().Entity;
            row.TraceParent.ShouldBe(traceParent);
            row.CorrelationId.ShouldBe("person-correlation");
            row.TraceParent.ShouldNotBe("person-correlation");
            row.TraceParent.ShouldNotBe("requested-trace");
        }

        private static Activity StartParent()
        {
            var activity = new Activity("post");
            activity.SetIdFormat(ActivityIdFormat.W3C);
            activity.ActivityTraceFlags = ActivityTraceFlags.Recorded;
            activity.Start();
            return activity;
        }

        private static ActivityListener Listen()
        {
            var listener = new ActivityListener
            {
                ShouldListenTo = static source => source.Name == LearningTelemetry.Name,
                Sample = static (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            };
            ActivitySource.AddActivityListener(listener);
            return listener;
        }

        private static OutboxDelivery Delivery(string traceParent, string correlationId)
        {
            return new OutboxDelivery(
                1,
                Guid.CreateVersion7(),
                KafkaTopics.Catalog,
                "linq",
                EventName.For<CoursePublishedV1>(),
                1,
                "{\"n\":1}",
                correlationId,
                traceParent);
        }
    }
}
