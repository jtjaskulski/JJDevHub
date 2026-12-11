using JJDevHub.EventStore;
using JJDevHub.EventStore.Postgres;
using JJDevHub.Shared.Kernel;

using Npgsql;

namespace News.Infrastructure.Persistence
{
    public sealed class NewsEventStore(NewsWrite write, PostgresEventStore store) : IEventStore
    {
        public async Task<Result> Append(
            StreamKey streamId,
            int expectedVersion,
            IReadOnlyList<NewEvent> events,
            CancellationToken cancellationToken)
        {
            NpgsqlTransaction transaction = await write.TransactionAsync(cancellationToken);
            Result appended = await store.Append(
                await write.ConnectionAsync(cancellationToken),
                transaction,
                streamId,
                expectedVersion,
                events,
                cancellationToken);
            if (!appended.IsSuccess)
            {
                await write.RollbackAsync();
            }

            return appended;
        }

        public async Task<Result<IReadOnlyList<StreamEvent>>> Read(
            StreamKey streamId,
            CancellationToken cancellationToken)
        {
            NpgsqlConnection connection = await write.ConnectionAsync(cancellationToken);
            return await store.Read(connection, write.Transaction, streamId, cancellationToken);
        }

        public async Task<Result<IReadOnlyList<StoredEvent>>> ReadAfter(
            long position,
            CancellationToken cancellationToken)
        {
            NpgsqlConnection connection = await write.ConnectionAsync(cancellationToken);
            return await store.ReadAfter(connection, write.Transaction, position, cancellationToken);
        }
    }
}