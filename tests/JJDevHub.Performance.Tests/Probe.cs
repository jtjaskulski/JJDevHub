using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;

namespace JJDevHub.Performance.Tests
{
    public static class Probe
    {
        public static async Task<(long P95Milliseconds, int SampleCount)> MeasureAsync(
            Func<CancellationToken, Task<HttpResponseMessage>> send,
            int warmup,
            int measured,
            int concurrency,
            CancellationToken cancellationToken)
        {
            await ExecuteAsync(send, warmup, concurrency, null, cancellationToken);
            var samples = new ConcurrentBag<long>();
            await ExecuteAsync(send, measured, concurrency, samples, cancellationToken);
            long[] taken = samples.ToArray();
            return (Percentile.P95(taken), taken.Length);
        }

        public static bool IsUnder(long p95Milliseconds, long thresholdMilliseconds)
        {
            return p95Milliseconds < thresholdMilliseconds;
        }

        private static async Task ExecuteAsync(
            Func<CancellationToken, Task<HttpResponseMessage>> send,
            int count,
            int concurrency,
            ConcurrentBag<long>? samples,
            CancellationToken cancellationToken)
        {
            int[] failures = [0];
            var options = new ParallelOptions
            {
                MaxDegreeOfParallelism = concurrency,
                CancellationToken = cancellationToken,
            };
            await Parallel.ForEachAsync(Enumerable.Range(0, count), options, async (_, token) =>
            {
                long started = Stopwatch.GetTimestamp();
                using HttpResponseMessage response = await send(token);
                await response.Content.ReadAsByteArrayAsync(token);
                if (response.StatusCode != HttpStatusCode.OK)
                {
                    Interlocked.Increment(ref failures[0]);
                    return;
                }

                if (samples is null)
                {
                    return;
                }

                TimeSpan elapsed = Stopwatch.GetElapsedTime(started);
                long milliseconds = (long)Math.Ceiling(elapsed.TotalMilliseconds);
                samples.Add(milliseconds);
            });

            if (failures[0] > 0)
            {
                throw new InvalidOperationException("Odpowiedź inna niż 200.");
            }
        }
    }
}