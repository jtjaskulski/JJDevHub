using Cv.Infrastructure.Read;

using Testcontainers.PostgreSql;

namespace Cv.Projector.Tests
{
    public sealed class CvReadPostgres : IAsyncLifetime
    {
        private PostgreSqlContainer? _postgres;

        public string ConnectionString { get; private set; } = "";

        public async ValueTask InitializeAsync()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            PostgreSqlContainer postgres = new PostgreSqlBuilder("postgres:18").Build();
            _postgres = postgres;
            try
            {
                await postgres.StartAsync(cancellationToken);
                ConnectionString = postgres.GetConnectionString();
                await CvReadSchema.ApplyAsync(ConnectionString, cancellationToken);
            }
            catch
            {
                await DisposeAsync();
                throw;
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (_postgres is not null)
            {
                await _postgres.DisposeAsync();
            }
        }
    }
}