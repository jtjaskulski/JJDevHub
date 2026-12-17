using System.Net;

using Shouldly;

namespace JJDevHub.Performance.Tests
{
    public sealed class ProbeTests
    {
        [Fact]
        public async Task Probe_excludes_warmup_from_the_sample()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;

            (long _, int samples) = await Probe.MeasureAsync(
                static _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)),
                warmup: 10,
                measured: 4,
                concurrency: 4,
                cancellationToken);

            samples.ShouldBe(4);
        }

        [Fact]
        public async Task Probe_rejects_non_success_status()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var sequence = new StatusSequence();

            await Should.ThrowAsync<InvalidOperationException>(() => Probe.MeasureAsync(
                _ => sequence.Next(2),
                warmup: 2,
                measured: 3,
                concurrency: 1,
                cancellationToken));
        }

        [Fact]
        public async Task Probe_rejects_non_success_during_warmup()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;

            await Should.ThrowAsync<InvalidOperationException>(() => Probe.MeasureAsync(
                static _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)),
                warmup: 1,
                measured: 1,
                concurrency: 1,
                cancellationToken));
        }

        [Fact]
        public void Latency_threshold_is_strictly_under()
        {
            Probe.IsUnder(99, 100).ShouldBeTrue();
            Probe.IsUnder(100, 100).ShouldBeFalse();
        }

        private sealed class StatusSequence
        {
            private int _calls;

            public Task<HttpResponseMessage> Next(int warmup)
            {
                int call = Interlocked.Increment(ref _calls);
                HttpStatusCode status = call <= warmup
                    ? HttpStatusCode.OK
                    : HttpStatusCode.InternalServerError;
                return Task.FromResult(new HttpResponseMessage(status));
            }
        }
    }
}