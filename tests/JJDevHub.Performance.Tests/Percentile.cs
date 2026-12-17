namespace JJDevHub.Performance.Tests
{
    public static class Percentile
    {
        public static long P95(IReadOnlyList<long> samples)
        {
            if (samples.Count == 0)
            {
                throw new InvalidOperationException("Brak próbek.");
            }

            long[] ordered = samples.ToArray();
            Array.Sort(ordered);
            int rank = (int)((samples.Count * 95L + 99L) / 100L);
            return ordered[rank - 1];
        }
    }
}