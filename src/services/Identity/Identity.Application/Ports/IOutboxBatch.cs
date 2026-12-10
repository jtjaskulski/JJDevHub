namespace Identity.Application.Ports
{
    public interface IOutboxBatch : IAsyncDisposable
    {
        IReadOnlyList<OutboxDelivery> Rows { get; }

        Task MarkPublishedAsync(DateTimeOffset publishedAt, CancellationToken cancellationToken);

        Task RecordFailureAsync(string error, CancellationToken cancellationToken);
    }
}
