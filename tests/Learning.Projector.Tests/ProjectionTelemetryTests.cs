using System.Diagnostics.Metrics;
using System.Reflection;
using System.Text;

using Confluent.Kafka;

using JJDevHub.Shared.Kernel;

using Learning.Contracts;
using Learning.Contracts.Catalog;
using Learning.Infrastructure.Messaging;
using Learning.Infrastructure.Read;
using Learning.Infrastructure.Telemetry;
using Learning.Projector;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

using Shouldly;

namespace Learning.Projector.Tests
{
    [Collection(ProjectorTelemetryCollection.Name)]
    public sealed class ProjectionTelemetryTests
    {
        private static readonly DateTimeOffset Now = new(2026, 12, 10, 3, 4, 15, TimeSpan.Zero);

        [Fact]
        public async Task First_lesson_records_lag_and_stored()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var measurements = new ProjectionMeasurements();
            CatalogConsumer consumer = Consumer(new ScriptedProjection(true), Clock());
            ConsumeResult<string, string> lesson = Lesson("linq", Now.AddSeconds(-10));

            CatalogHandled handled = await consumer.HandleOnceAsync(lesson, cancellationToken);

            handled.Registered.ShouldBeTrue();
            measurements.Lessons.Count.ShouldBe(1);
            measurements.Lessons[0].Value.ShouldBe(1);
            measurements.Lag.ShouldBe([10d]);
            AssertLessonTags(measurements.Lessons[0].Tags, LearningTelemetry.ResultStored, "linq");
            AssertKindOnly(measurements.LagTags[0], CatalogKinds.Lesson, "linq");
        }

        [Fact]
        public async Task Duplicate_lesson_skips_lag()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var measurements = new ProjectionMeasurements();
            CatalogConsumer consumer = Consumer(new RepeatProjection(), Clock());
            ConsumeResult<string, string> lesson = Lesson("linq", Now.AddSeconds(-10));

            CatalogHandled first = await consumer.HandleOnceAsync(lesson, cancellationToken);
            CatalogHandled second = await consumer.HandleOnceAsync(lesson, cancellationToken);

            first.Registered.ShouldBeTrue();
            second.Registered.ShouldBeFalse();
            measurements.Lag.Count.ShouldBe(1);
            measurements.Lessons.Count.ShouldBe(2);
            AssertLessonTags(measurements.Lessons[1].Tags, LearningTelemetry.ResultDuplicate, "linq");
        }

        [Fact]
        public async Task Course_does_not_increment_lessons_published()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var measurements = new ProjectionMeasurements();
            CatalogConsumer consumer = Consumer(new ScriptedProjection(true), Clock());
            ConsumeResult<string, string> course = Course("linq", Now.AddSeconds(-10));

            CatalogHandled handled = await consumer.HandleOnceAsync(course, cancellationToken);

            handled.Registered.ShouldBeTrue();
            measurements.Lessons.ShouldBeEmpty();
            measurements.Lag.ShouldBe([10d]);
            AssertKindOnly(measurements.LagTags[0], CatalogKinds.Course, "linq");
        }

        [Fact]
        public async Task Loop_log_keeps_slug_out_of_the_template()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var logger = new TemplateLogger();
            CatalogConsumer consumer = Consumer(new ScriptedProjection(true), Clock(), logger);

            CatalogHandled handled = await consumer.HandleOnceAsync(Lesson("linq", Now), cancellationToken);

            handled.Registered.ShouldBeTrue();
            string template = logger.Template ?? "";
            template.ShouldBe("Zapisano {Slug}.");
            logger.Slug.ShouldBe("linq");
            template.ShouldNotContain("linq");
        }

        private static void AssertLessonTags(List<KeyValuePair<string, object?>> tags, string result, string slug)
        {
            tags.ShouldContain(tag => tag.Key == LearningTelemetry.KindTag && (string?)tag.Value == CatalogKinds.Lesson);
            tags.ShouldContain(tag => tag.Key == LearningTelemetry.ResultTag && (string?)tag.Value == result);
            AssertNoSlug(tags, slug);
        }

        private static void AssertKindOnly(List<KeyValuePair<string, object?>> tags, string kind, string slug)
        {
            tags.ShouldContain(tag => tag.Key == LearningTelemetry.KindTag && (string?)tag.Value == kind);
            tags.ShouldNotContain(tag => tag.Key == LearningTelemetry.ResultTag);
            AssertNoSlug(tags, slug);
        }

        private static void AssertNoSlug(List<KeyValuePair<string, object?>> tags, string slug)
        {
            foreach (KeyValuePair<string, object?> tag in tags)
            {
                tag.Key.ShouldNotBe("slug");
                if (tag.Value is string text)
                {
                    text.ShouldNotBe(slug);
                }
            }
        }

        private static FakeTimeProvider Clock()
        {
            return new FakeTimeProvider(Now);
        }

        private static CatalogConsumer Consumer(ICatalogProjection projection, TimeProvider clock, ILogger<CatalogConsumer>? logger = null)
        {
            IConsumer<string, string> kafka = DispatchProxy.Create<IConsumer<string, string>, SilentConsumer>();
            return new CatalogConsumer(
                projection,
                new IdleDeadLetter(),
                kafka,
                logger ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<CatalogConsumer>.Instance,
                clock,
                5);
        }

        private static ConsumeResult<string, string> Lesson(string slug, DateTimeOffset occurredAt)
        {
            string payload = ContractJson.Serialize(new LessonPublishedV1(slug, "basics", "Wstęp", "Intro", "public", 0, occurredAt));
            return Message(slug, payload, EventName.For<LessonPublishedV1>(), 1);
        }

        private static ConsumeResult<string, string> Course(string slug, DateTimeOffset occurredAt)
        {
            string payload = ContractJson.Serialize(new CoursePublishedV1(slug, "dotnet", "Linq", "Linq", "public", occurredAt));
            return Message(slug, payload, EventName.For<CoursePublishedV1>(), 1);
        }

        private static ConsumeResult<string, string> Message(string slug, string payload, string type, int schemaVersion)
        {
            var headers = new Headers();
            headers.Add(MessageHeaders.MessageId, Encoding.UTF8.GetBytes(Guid.CreateVersion7().ToString("D")));
            headers.Add(MessageHeaders.MessageType, Encoding.UTF8.GetBytes(type));
            headers.Add(MessageHeaders.SchemaVersion, Encoding.UTF8.GetBytes(schemaVersion.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            return new ConsumeResult<string, string>
            {
                TopicPartitionOffset = new TopicPartitionOffset(KafkaTopics.Catalog, 0, Offset.Unset),
                Message = new Message<string, string>
                {
                    Key = slug,
                    Value = payload,
                    Headers = headers,
                },
            };
        }

        private sealed class ScriptedProjection(bool registered) : ICatalogProjection
        {
            public Task<bool> ApplyAsync(Guid messageId, CatalogRow row, CancellationToken cancellationToken)
            {
                return Task.FromResult(registered);
            }
        }

        private sealed class RepeatProjection : ICatalogProjection
        {
            private int _calls;

            public Task<bool> ApplyAsync(Guid messageId, CatalogRow row, CancellationToken cancellationToken)
            {
                _calls++;
                return Task.FromResult(_calls == 1);
            }
        }

        private sealed class IdleDeadLetter : IDeadLetter
        {
            public Task PublishAsync(ConsumeResult<string, string> result, string error, CancellationToken cancellationToken)
            {
                throw new InvalidOperationException(error);
            }
        }

        public class SilentConsumer : DispatchProxy
        {
            protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
            {
                return null;
            }
        }

        private sealed class TemplateLogger : ILogger<CatalogConsumer>
        {
            public string? Template { get; private set; }

            public string? Slug { get; private set; }

            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull
            {
                return null;
            }

            public bool IsEnabled(LogLevel logLevel)
            {
                return true;
            }

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                if (state is IReadOnlyList<KeyValuePair<string, object>> pairs)
                {
                    Read(pairs);
                    return;
                }

                if (state is IReadOnlyList<KeyValuePair<string, object?>> nullablePairs)
                {
                    ReadNullable(nullablePairs);
                }
            }

            private void Read(IReadOnlyList<KeyValuePair<string, object>> pairs)
            {
                for (int index = 0; index < pairs.Count; index++)
                {
                    Assign(pairs[index].Key, pairs[index].Value);
                }
            }

            private void ReadNullable(IReadOnlyList<KeyValuePair<string, object?>> pairs)
            {
                for (int index = 0; index < pairs.Count; index++)
                {
                    Assign(pairs[index].Key, pairs[index].Value);
                }
            }

            private void Assign(string key, object? value)
            {
                if (key == "{OriginalFormat}" && value is string template)
                {
                    Template = template;
                }

                if (key == "Slug" && value is string slug)
                {
                    Slug = slug;
                }
            }
        }

        private sealed class ProjectionMeasurements : IDisposable
        {
            private readonly MeterListener _listener = new();

            public ProjectionMeasurements()
            {
                _listener.InstrumentPublished = (instrument, listener) =>
                {
                    if (instrument.Meter.Name != LearningTelemetry.Name)
                    {
                        return;
                    }

                    if (instrument.Name is LearningTelemetry.LessonsPublishedName or LearningTelemetry.ProjectionLagName)
                    {
                        listener.EnableMeasurementEvents(instrument);
                    }
                };
                _listener.SetMeasurementEventCallback<long>((instrument, value, tags, state) =>
                {
                    if (instrument.Name == LearningTelemetry.LessonsPublishedName)
                    {
                        Lessons.Add((value, Copy(tags)));
                    }
                });
                _listener.SetMeasurementEventCallback<double>((instrument, value, tags, state) =>
                {
                    if (instrument.Name == LearningTelemetry.ProjectionLagName)
                    {
                        Lag.Add(value);
                        LagTags.Add(Copy(tags));
                    }
                });
                _listener.Start();
            }

            public List<(long Value, List<KeyValuePair<string, object?>> Tags)> Lessons { get; } = [];

            public List<double> Lag { get; } = [];

            public List<List<KeyValuePair<string, object?>>> LagTags { get; } = [];

            public void Dispose()
            {
                _listener.Dispose();
            }

            private static List<KeyValuePair<string, object?>> Copy(ReadOnlySpan<KeyValuePair<string, object?>> tags)
            {
                var copy = new List<KeyValuePair<string, object?>>(tags.Length);
                foreach (KeyValuePair<string, object?> tag in tags)
                {
                    copy.Add(tag);
                }

                return copy;
            }
        }
    }
}
