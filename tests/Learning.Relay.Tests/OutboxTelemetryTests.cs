using System.Diagnostics;
using System.Diagnostics.Metrics;

using Learning.Application.Ports;
using Learning.Contracts;
using Learning.Infrastructure.Telemetry;
using Learning.Relay;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Shouldly;

namespace Learning.Relay.Tests
{
    [Collection(RelayTelemetryCollection.Name)]
    public sealed class OutboxTelemetryTests
    {
        [Fact]
        public async Task Producer_span_is_producer_and_omits_payload()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var reader = new ScriptedOutbox();
            var producer = new RecordingProducer();
            Guid messageId = Guid.CreateVersion7();
            reader.Batches.Enqueue([Row(messageId)]);
            var stopped = new List<StoppedSpan>();
            using ActivityListener listener = Listen(stopped);
            OutboxPublisher publisher = Publisher(reader, producer);

            int published = await publisher.PublishOnceAsync(cancellationToken);

            published.ShouldBe(1);
            stopped.Count.ShouldBe(1);
            StoppedSpan span = stopped[0];
            span.Name.ShouldBe(LearningTelemetry.ProducerSpanName);
            span.Kind.ShouldBe(ActivityKind.Producer);
            span.Tags.ShouldContain(tag => tag.Key == LearningTelemetry.MessagingSystem && (string?)tag.Value == LearningTelemetry.KafkaSystem);
            span.Tags.ShouldContain(tag => tag.Key == LearningTelemetry.MessagingDestination && (string?)tag.Value == KafkaTopics.Catalog);
            span.Tags.ShouldContain(tag => tag.Key == LearningTelemetry.MessagingMessageId && (string?)tag.Value == messageId.ToString("D"));
            foreach (KeyValuePair<string, object?> tag in span.Tags)
            {
                if (tag.Value is string text)
                {
                    text.ShouldNotContain("{\"n\":1}");
                }
            }
        }

        [Fact]
        public async Task Outbox_counter_grows_only_after_mark()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var measurements = new OutboxMeasurements();
            var failedReader = new ScriptedOutbox();
            var failedProducer = new RecordingProducer { FailKey = "later" };
            failedReader.Batches.Enqueue([Row(Guid.CreateVersion7(), "later")]);
            OutboxPublisher failed = Publisher(failedReader, failedProducer);

            int failedCount = await failed.PublishOnceAsync(cancellationToken);

            failedCount.ShouldBe(0);
            failedReader.PublishedAt.ShouldBeEmpty();
            measurements.Total.ShouldBe(0);
            var reader = new ScriptedOutbox();
            reader.Batches.Enqueue([Row(Guid.CreateVersion7(), "one"), Row(Guid.CreateVersion7(), "two")]);
            OutboxPublisher publisher = Publisher(reader, new RecordingProducer());

            int published = await publisher.PublishOnceAsync(cancellationToken);

            published.ShouldBe(2);
            reader.PublishedAt.Count.ShouldBe(1);
            measurements.Total.ShouldBe(2);
        }

        [Fact]
        public async Task Meter_failure_after_mark_keeps_published_at()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var measurements = new OutboxMeasurements { ThrowOnPublish = true };
            var reader = new ScriptedOutbox();
            reader.Batches.Enqueue([Row(Guid.CreateVersion7())]);
            OutboxPublisher publisher = Publisher(reader, new RecordingProducer());

            int published = await publisher.PublishOnceAsync(cancellationToken);

            published.ShouldBe(1);
            reader.PublishedAt.Count.ShouldBe(1);
            reader.Errors.ShouldBeEmpty();
        }

        [Fact]
        public async Task Telemetry_host_starts_when_exporter_endpoint_is_closed()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            HostApplicationBuilder builder = Host.CreateApplicationBuilder();
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["OTEL_EXPORTER_OTLP_ENDPOINT"] = "http://127.0.0.1:9",
                ["OTEL_EXPORTER_OTLP_TIMEOUT"] = "1000",
            });
            builder.AddLearningTelemetry();
            using IHost host = builder.Build();

            await host.StartAsync(cancellationToken);
            await host.StopAsync(cancellationToken);
        }

        private static OutboxPublisher Publisher(ScriptedOutbox reader, RecordingProducer producer)
        {
            var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 10, 3, 4, 5, TimeSpan.Zero));
            return new OutboxPublisher(
                reader,
                producer,
                new PublishResilience(new RelayResilienceOptions(), time),
                time,
                NullLogger<OutboxPublisher>.Instance,
                TimeSpan.FromMilliseconds(500));
        }

        private static OutboxDelivery Row(Guid messageId, string key = "linq")
        {
            return new OutboxDelivery(
                1,
                messageId,
                KafkaTopics.Catalog,
                key,
                "learning.course-published.v1",
                1,
                "{\"n\":1}",
                "corr",
                null);
        }

        private static ActivityListener Listen(List<StoppedSpan> stopped)
        {
            var listener = new ActivityListener
            {
                ShouldListenTo = static source => source.Name == LearningTelemetry.Name,
                Sample = static (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
                ActivityStopped = activity =>
                {
                    if (activity.OperationName != LearningTelemetry.ProducerSpanName)
                    {
                        return;
                    }

                    var tags = new List<KeyValuePair<string, object?>>();
                    foreach (KeyValuePair<string, object?> tag in activity.TagObjects)
                    {
                        tags.Add(new KeyValuePair<string, object?>(tag.Key, tag.Value));
                    }

                    stopped.Add(new StoppedSpan(activity.OperationName, activity.Kind, tags));
                },
            };
            ActivitySource.AddActivityListener(listener);
            return listener;
        }

        private sealed record StoppedSpan(string Name, ActivityKind Kind, List<KeyValuePair<string, object?>> Tags);

        private sealed class OutboxMeasurements : IDisposable
        {
            private readonly MeterListener _listener = new();

            public OutboxMeasurements()
            {
                _listener.InstrumentPublished = (instrument, listener) =>
                {
                    if (instrument.Meter.Name == LearningTelemetry.Name && instrument.Name == LearningTelemetry.OutboxPublishedName)
                    {
                        listener.EnableMeasurementEvents(instrument);
                    }
                };
                _listener.SetMeasurementEventCallback<long>((instrument, value, tags, state) =>
                {
                    if (instrument.Name != LearningTelemetry.OutboxPublishedName)
                    {
                        return;
                    }

                    if (ThrowOnPublish)
                    {
                        throw new InvalidOperationException("collector padł");
                    }

                    Total += value;
                });
                _listener.Start();
            }

            public long Total { get; private set; }

            public bool ThrowOnPublish { get; init; }

            public void Dispose()
            {
                _listener.Dispose();
            }
        }
    }
}