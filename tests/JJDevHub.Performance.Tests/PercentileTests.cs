using Shouldly;

namespace JJDevHub.Performance.Tests
{
    public sealed class PercentileTests
    {
        [Fact]
        public void Percentile95_of_known_sample_is_stable()
        {
            long[] samples = Sequence(100, ascending: true);

            long percentile = Percentile.P95(samples);

            percentile.ShouldBe(95);
        }

        [Fact]
        public void Percentile95_of_even_count_is_the_locked_rank()
        {
            long[] samples = Sequence(20, ascending: true);

            long percentile = Percentile.P95(samples);

            percentile.ShouldBe(19);
        }

        [Fact]
        public void Percentile95_sorts_the_sample()
        {
            long[] samples = Sequence(100, ascending: false);

            long percentile = Percentile.P95(samples);

            percentile.ShouldBe(95);
        }

        [Fact]
        public void Percentile95_of_one_sample_is_that_sample()
        {
            long percentile = Percentile.P95([7L]);

            percentile.ShouldBe(7L);
        }

        [Fact]
        public void Percentile95_of_empty_sample_fails()
        {
            Should.Throw<InvalidOperationException>(() => Percentile.P95([]));
        }

        [Fact]
        public void Percentile95_keeps_the_tail()
        {
            long[] samples = [1L, 1L, 1L, 1L, 1L, 1L, 1L, 1L, 1L, 10000L];

            long percentile = Percentile.P95(samples);

            percentile.ShouldBe(10000L);
        }

        private static long[] Sequence(int count, bool ascending)
        {
            long[] samples = new long[count];
            for (int index = 0; index < samples.Length; index++)
            {
                samples[index] = ascending ? index + 1L : count - index;
            }

            return samples;
        }
    }
}