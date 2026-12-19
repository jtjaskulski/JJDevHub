using Npgsql;

namespace News.Infrastructure.Persistence
{
    public sealed class NewsWrite(string connectionString) : IAsyncDisposable
    {
        private NpgsqlConnection? _connection;
        private NpgsqlTransaction? _transaction;

        public NpgsqlTransaction? Transaction => _transaction;

        public async Task<NpgsqlConnection> ConnectionAsync(CancellationToken cancellationToken)
        {
            if (_connection is not null)
            {
                return _connection;
            }

            var connection = new NpgsqlConnection(Required());
            await connection.OpenAsync(cancellationToken);
            _connection = connection;
            return connection;
        }

        public async Task<NpgsqlTransaction> TransactionAsync(CancellationToken cancellationToken)
        {
            if (_transaction is not null)
            {
                return _transaction;
            }

            NpgsqlConnection connection = await ConnectionAsync(cancellationToken);
            _transaction = await connection.BeginTransactionAsync(cancellationToken);
            return _transaction;
        }

        public async Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            if (_transaction is null)
            {
                return;
            }

            await _transaction.CommitAsync(cancellationToken);
            await _transaction.DisposeAsync();
            _transaction = null;
        }

        public async Task RollbackAsync()
        {
            if (_transaction is null)
            {
                return;
            }

            await _transaction.RollbackAsync();
            await _transaction.DisposeAsync();
            _transaction = null;
        }

        public async Task<NpgsqlTransaction> BeginFollowUpAsync(CancellationToken cancellationToken)
        {
            await RollbackAsync();
            NpgsqlConnection connection = await ConnectionAsync(cancellationToken);
            return await connection.BeginTransactionAsync(cancellationToken);
        }

        public async ValueTask DisposeAsync()
        {
            if (_transaction is not null)
            {
                await _transaction.RollbackAsync();
                await _transaction.DisposeAsync();
                _transaction = null;
            }

            if (_connection is not null)
            {
                await _connection.DisposeAsync();
                _connection = null;
            }
        }

        private string Required()
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Brak connection stringa news-write.");
            }

            return connectionString;
        }
    }
}