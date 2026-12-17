[assembly: CaptureConsole]

namespace JJDevHub.Performance.Tests
{
    [CollectionDefinition(nameof(PerformanceCollection), DisableParallelization = true)]
    public sealed class PerformanceCollection
    {
    }
}