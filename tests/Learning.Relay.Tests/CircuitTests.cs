using System.Net;

using Learning.Application.Ports;
using Learning.Relay;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Polly.CircuitBreaker;

using Shouldly;

namespace Learning.Relay.Tests
{
    public sealed class CircuitTests
    {
        [Fact]
        public async Task Open_circuit_does_not_call_producer()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var time = new FakeTimeProvider();
            PublishResilience resilience = Resilience(time);
            var calls = new Calls();
            int atOpen = await OpenAsync(resilience, calls, cancellationToken);

            await Should.ThrowAsync<BrokenCircuitException>(async () =>
                await resilience.ExecuteAsync(calls.Fail, cancellationToken));

            calls.Count.ShouldBe(atOpen);
        }

        [Fact]
        public async Task Open_circuit_skips_for_update()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var time = new FakeTimeProvider();
            PublishResilience resilience = Resilience(time);
            await OpenAsync(resilience, new Calls(), cancellationToken);
            var reader = new ScriptedOutbox();
            reader.Batches.Enqueue([Row()]);
            var producer = new RecordingProducer();
            var publisher = new OutboxPublisher(
                reader,
                producer,
                resilience,
                time,
                NullLogger<OutboxPublisher>.Instance,
                TimeSpan.FromMilliseconds(500));

            int published = await publisher.PublishOnceAsync(cancellationToken);

            published.ShouldBe(0);
            reader.LockCalls.ShouldBe(0);
            reader.DeleteCalls.ShouldBe(0);
            producer.ProduceCalls.ShouldBe(0);
        }

        [Fact]
        public async Task Produce_timeout_records_failure_and_skips_published_at()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var reader = new ScriptedOutbox();
            reader.Batches.Enqueue([Row()]);
            var producer = new RecordingProducer { WaitForCancel = true };
            var publisher = new OutboxPublisher(
                reader,
                producer,
                new PublishResilience(new RelayResilienceOptions { ProduceTimeoutMs = 100 }, TimeProvider.System),
                TimeProvider.System,
                NullLogger<OutboxPublisher>.Instance,
                TimeSpan.FromMilliseconds(500));

            int published = await publisher.PublishOnceAsync(cancellationToken);

            published.ShouldBe(0);
            reader.PublishedAt.ShouldBeEmpty();
            reader.Errors.Count.ShouldBe(1);
        }

        [Fact]
        public async Task Broken_circuit_allows_one_call_after_break()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var time = new FakeTimeProvider();
            RelayResilienceOptions options = RelayResilienceOptions.Read(new ConfigurationBuilder().Build());
            PublishResilience resilience = new(options, time);
            var calls = new Calls();
            int atOpen = await OpenAsync(resilience, calls, cancellationToken);
            time.Advance(TimeSpan.FromMilliseconds(options.BreakDurationMs));

            await Should.ThrowAsync<InvalidOperationException>(async () =>
                await resilience.ExecuteAsync(calls.Fail, cancellationToken));

            calls.Count.ShouldBe(atOpen + 1);
        }

        [Fact]
        public void Default_resilience_matches_the_spec()
        {
            RelayResilienceOptions options = RelayResilienceOptions.Read(new ConfigurationBuilder().Build());

            options.ProduceTimeoutMs.ShouldBe(5_000);
            options.FailureRatio.ShouldBe(0.5);
            options.SamplingDurationMs.ShouldBe(30_000);
            options.MinimumThroughput.ShouldBe(10);
            options.BreakDurationMs.ShouldBe(15_000);
        }

        [Fact]
        public void Resilience_rejects_window_under_half_second()
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Relay:Resilience:SamplingDurationMs"] = "50",
                })
                .Build();

            InvalidOperationException exception = Should.Throw<InvalidOperationException>(
                () => RelayResilienceOptions.Read(configuration));

            exception.Message.ShouldBe("Zły Relay:Resilience:SamplingDurationMs.");
        }

        private static PublishResilience Resilience(TimeProvider time)
        {
            return new PublishResilience(RelayResilienceOptions.Read(new ConfigurationBuilder().Build()), time);
        }

        private static async Task<int> OpenAsync(
            PublishResilience resilience,
            Calls calls,
            CancellationToken cancellationToken)
        {
            for (int attempt = 0; attempt < 30; attempt++)
            {
                try
                {
                    await resilience.ExecuteAsync(calls.Fail, cancellationToken);
                }
                catch (BrokenCircuitException)
                {
                    return calls.Count;
                }
                catch (InvalidOperationException)
                {
                }
            }

            throw new InvalidOperationException("Obwód nie otworzył się.");
        }

        private static OutboxDelivery Row()
        {
            return new OutboxDelivery(
                1,
                Guid.CreateVersion7(),
                "learning.catalog",
                "linq",
                "learning.course-published.v1",
                1,
                "{\"n\":1}",
                "corr",
                null);
        }

        private sealed class Calls
        {
            public int Count { get; private set; }

            public ValueTask Fail(CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Count++;
                throw new InvalidOperationException("produce padł");
            }
        }
    }
}