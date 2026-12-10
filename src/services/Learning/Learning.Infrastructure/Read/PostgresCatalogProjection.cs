using Npgsql;

namespace Learning.Infrastructure.Read
{
    public sealed class PostgresCatalogProjection(string connectionString) : ICatalogProjection
    {
        private readonly string _connectionString = Required(connectionString);

        public async Task<bool> ApplyAsync(Guid messageId, CatalogRow row, CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);
            await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync(cancellationToken);
            bool registered = await Inbox.TryRegisterAsync(connection, transaction, messageId, cancellationToken);
            if (!registered)
            {
                return false;
            }

            await ReadDocumentStore.UpsertAsync(connection, transaction, row, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }

        private static string Required(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException("Brak connection stringa learning-read.");
            }

            return value;
        }
    }
}