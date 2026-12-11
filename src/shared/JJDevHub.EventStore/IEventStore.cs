using JJDevHub.Shared.Kernel;

namespace JJDevHub.EventStore
{
    public interface IEventStore
    {
        Task<Result> Append(
            StreamKey streamId,
            int expectedVersion,
            IReadOnlyList<NewEvent> events,
            CancellationToken cancellationToken);

        Task<Result<IReadOnlyList<StreamEvent>>> Read(
            StreamKey streamId,
            CancellationToken cancellationToken);

        Task<Result<IReadOnlyList<StoredEvent>>> ReadAfter(
            long position,
            CancellationToken cancellationToken);
    }
}