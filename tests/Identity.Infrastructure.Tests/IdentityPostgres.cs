using EFCore.NamingConventions;

using Identity.Application;
using Identity.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Testcontainers.PostgreSql;

namespace Identity.Infrastructure.Tests
{
    internal static class IdentityPostgres
    {
        internal static async Task<Running> StartAsync(CancellationToken cancellationToken)
        {
            PostgreSqlContainer container = new PostgreSqlBuilder("postgres:18")
                .WithDatabase("identity_write")
                .Build();
            await container.StartAsync(cancellationToken);
            return new Running(container, container.GetConnectionString());
        }

        internal static async Task MigrateAsync(string connectionString, CancellationToken cancellationToken)
        {
            await using IdentityDbContext context = Context(connectionString);
            await context.Database.MigrateAsync(cancellationToken);
        }

        internal static ServiceProvider Provider(string connectionString, CaptureLoggerProvider logs)
        {
            var services = new ServiceCollection();
            services.AddLogging(logging =>
            {
                logging.ClearProviders();
                logging.AddProvider(logs);
                logging.SetMinimumLevel(LogLevel.Trace);
                logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.None);
            });
            services.AddIdentityApplication();
            services.AddIdentityPersistence(connectionString);
            return services.BuildServiceProvider();
        }

        internal static IdentityDbContext Context(string connectionString)
        {
            var options = new DbContextOptionsBuilder<IdentityDbContext>()
                .UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention()
                .UseOpenIddict()
                .Options;
            return new IdentityDbContext(options);
        }

        internal sealed class Running : IAsyncDisposable
        {
            private readonly PostgreSqlContainer _container;

            internal Running(PostgreSqlContainer container, string write)
            {
                _container = container;
                Write = write;
            }

            internal string Write { get; }

            public ValueTask DisposeAsync()
            {
                return _container.DisposeAsync();
            }
        }
    }
}