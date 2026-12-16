using System.Security.Cryptography;

using JJDevHub.Shared.Kernel;

using Learning.Application.Ports;
using Learning.Application.UseCases.Commands;
using Learning.Application.UseCases.Handlers;
using Learning.Domain;

using Microsoft.Extensions.DependencyInjection;

using Npgsql;

using Testcontainers.PostgreSql;

namespace Learning.Api.Tests
{
    public sealed class LearningApiPostgres : IAsyncLifetime
    {
        private PostgreSqlContainer? _container;
        private LearningApplicationFactory? _factory;

        public string WriteConnection { get; private set; } = "";

        public string ReadConnection { get; private set; } = "";

        public HttpClient CreateClient()
        {
            if (_factory is null)
            {
                throw new InvalidOperationException("Brak hosta.");
            }

            return _factory.CreateClient();
        }

        public SqlLog Sql
        {
            get
            {
                if (_factory is null)
                {
                    throw new InvalidOperationException("Brak hosta.");
                }

                return _factory.Sql;
            }
        }

        public CourseReadCounter CourseReads
        {
            get
            {
                if (_factory is null)
                {
                    throw new InvalidOperationException("Brak hosta.");
                }

                return _factory.Services.GetRequiredService<CourseReadCounter>();
            }
        }

        public async ValueTask InitializeAsync()
        {
            string learningWritePassword = RandomNumberGenerator.GetHexString(32);
            string learningReadPassword = RandomNumberGenerator.GetHexString(32);
            _container = Build(learningWritePassword, learningReadPassword);
            await _container.StartAsync();
            WriteConnection = ConnectionString(_container, "learning_write", "learning_write_owner", learningWritePassword);
            ReadConnection = ConnectionString(_container, "learning_read", "learning_read_owner", learningReadPassword);
            _factory = LearningApplicationFactory.Postgres(WriteConnection, ReadConnection);
            await SeedAsync(_factory);
        }

        public async ValueTask DisposeAsync()
        {
            if (_factory is not null)
            {
                await _factory.DisposeAsync();
            }

            if (_container is not null)
            {
                await _container.DisposeAsync();
            }
        }

        public async Task<long> CountCoursesAsync(string slug, CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(WriteConnection);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand("SELECT COUNT(*) FROM courses WHERE slug = @slug", connection);
            command.Parameters.AddWithValue("slug", slug);
            object? scalar = await command.ExecuteScalarAsync(cancellationToken);
            if (scalar is not long count)
            {
                throw new InvalidOperationException("Brak liczby kursów.");
            }

            return count;
        }

        public async Task<long> CountLessonsAsync(string slug, CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(WriteConnection);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand("SELECT COUNT(*) FROM lessons WHERE slug = @slug", connection);
            command.Parameters.AddWithValue("slug", slug);
            object? scalar = await command.ExecuteScalarAsync(cancellationToken);
            if (scalar is not long count)
            {
                throw new InvalidOperationException("Brak liczby lekcji.");
            }

            return count;
        }

        private static PostgreSqlContainer Build(string learningWritePassword, string learningReadPassword)
        {
            string script = Path.Combine(AppContext.BaseDirectory, "001_databases.sql");
            if (!File.Exists(script))
            {
                throw new InvalidOperationException("Brak skryptu baz.");
            }

            PostgreSqlBuilder postgres = new PostgreSqlBuilder("postgres:18")
                .WithResourceMapping(new FileInfo(script), new FileInfo("/docker-entrypoint-initdb.d/001_databases.sql"));
            foreach (KeyValuePair<string, string> password in DatabasePasswords(learningWritePassword, learningReadPassword))
            {
                postgres = postgres.WithEnvironment(password.Key, password.Value);
            }

            return postgres.Build();
        }

        private static Dictionary<string, string> DatabasePasswords(string learningWritePassword, string learningReadPassword)
        {
            string[] names =
            [
                "IDENTITY_WRITE_PASSWORD",
                "IDENTITY_READ_PASSWORD",
                "NEWS_WRITE_PASSWORD",
                "NEWS_READ_PASSWORD",
                "LEARNING_WRITE_PASSWORD",
                "LEARNING_READ_PASSWORD",
                "CV_WRITE_PASSWORD",
                "CV_READ_PASSWORD",
                "CONTACT_WRITE_PASSWORD",
                "CONTACT_READ_PASSWORD",
            ];
            var passwords = new Dictionary<string, string>();
            foreach (string name in names)
            {
                if (name == "LEARNING_WRITE_PASSWORD")
                {
                    passwords[name] = learningWritePassword;
                    continue;
                }

                if (name == "LEARNING_READ_PASSWORD")
                {
                    passwords[name] = learningReadPassword;
                    continue;
                }

                passwords[name] = RandomNumberGenerator.GetHexString(32);
            }

            return passwords;
        }

        private static string ConnectionString(PostgreSqlContainer container, string database, string username, string password)
        {
            var builder = new NpgsqlConnectionStringBuilder
            {
                Host = container.Hostname,
                Port = container.GetMappedPublicPort(5432),
                Database = database,
                Username = username,
                Password = password,
            };
            return builder.ConnectionString;
        }

        private sealed class OwnerActor : ICurrentActor
        {
            public string Name => "owner";

            public bool IsOwner => true;

            public bool IsStudent => false;
        }

        private static async Task SeedAsync(LearningApplicationFactory factory)
        {
            await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
            IServiceProvider services = scope.ServiceProvider;
            Result<Slug> slug = Slug.Create("languages");
            Result<LocalizedText> name = LocalizedText.Create("Języki", "Languages");
            if (!slug.IsSuccess || !name.IsSuccess)
            {
                throw new InvalidOperationException("learning.seed.invalid");
            }

            Result<Category> category = Category.Publish(slug.Value, name.Value, TimeProvider.System);
            if (!category.IsSuccess)
            {
                throw new InvalidOperationException(category.Error.Code);
            }

            await services.GetRequiredService<ICategoryRepository>().AddAsync(category.Value, CancellationToken.None);
            await services.GetRequiredService<IUnitOfWork>().SaveChangesAsync(CancellationToken.None);
            var handler = new PublishTechnologyHandler(
                services.GetRequiredService<ITechnologyRepository>(),
                services.GetRequiredService<ICategoryRepository>(),
                services.GetRequiredService<IUnitOfWork>(),
                services.GetRequiredService<TimeProvider>(),
                services.GetRequiredService<IOutbox>(),
                services.GetRequiredService<ICorrelationId>(),
                new OwnerActor());
            Result<Guid> technology = await handler.HandleAsync(
                new PublishTechnologyCommand("dotnet", "languages", "C#", "C#"),
                CancellationToken.None);
            if (!technology.IsSuccess)
            {
                throw new InvalidOperationException(technology.Error.Code);
            }
        }
    }
}