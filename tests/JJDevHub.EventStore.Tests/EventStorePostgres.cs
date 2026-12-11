using JJDevHub.EventStore.Postgres;

using Npgsql;

using Testcontainers.PostgreSql;

namespace JJDevHub.EventStore.Tests
{
    public sealed class EventStorePostgres : IAsyncLifetime
    {
        private PostgreSqlContainer? _container;

        public string ConnectionString { get; private set; } = "";

        public async ValueTask InitializeAsync()
        {
            PostgreSqlContainer container = new PostgreSqlBuilder("postgres:18").Build();
            _container = container;
            await container.StartAsync();
            await CreateDatabaseAsync(container, CancellationToken.None);
        }

        public async ValueTask DisposeAsync()
        {
            if (_container is not null)
            {
                await _container.DisposeAsync();
            }
        }

        private async Task CreateDatabaseAsync(PostgreSqlContainer container, CancellationToken cancellationToken)
        {
            await using var admin = new NpgsqlConnection(container.GetConnectionString());
            await admin.OpenAsync(cancellationToken);
            await using var create = new NpgsqlCommand("CREATE DATABASE news_write", admin);
            await create.ExecuteNonQueryAsync(cancellationToken);
            var builder = new NpgsqlConnectionStringBuilder(container.GetConnectionString())
            {
                Database = "news_write",
            };
            ConnectionString = builder.ConnectionString;
            await EventStoreSchema.ApplyAsync(ConnectionString, cancellationToken);
        }
    }
}