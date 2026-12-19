using System.Security.Cryptography;

using EFCore.NamingConventions;

using JJDevHub.Shared.Kernel;

using Learning.Application;
using Learning.Application.Ports;
using Learning.Application.UseCases.Commands;
using Learning.Application.UseCases.Handlers;
using Learning.Domain;
using Learning.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Npgsql;

using Testcontainers.PostgreSql;

namespace Learning.Infrastructure.Tests
{
    internal static class LearningPostgres
    {
        internal static async Task<Running> StartAsync(CancellationToken cancellationToken)
        {
            string script = Path.Combine(AppContext.BaseDirectory, "001_databases.sql");
            if (!File.Exists(script))
            {
                throw new InvalidOperationException("Brak skryptu baz.");
            }

            string learningWritePassword = RandomNumberGenerator.GetHexString(32);
            string learningReadPassword = RandomNumberGenerator.GetHexString(32);
            PostgreSqlBuilder postgres = new PostgreSqlBuilder("postgres:18")
                .WithResourceMapping(
                    new FileInfo(script),
                    new FileInfo("/docker-entrypoint-initdb.d/001_databases.sql"));
            foreach (KeyValuePair<string, string> password in DatabasePasswords(learningWritePassword, learningReadPassword))
            {
                postgres = postgres.WithEnvironment(password.Key, password.Value);
            }

            PostgreSqlContainer container = postgres.Build();
            await container.StartAsync(cancellationToken);
            string write = ConnectionString(container, "learning_write", "learning_write_owner", learningWritePassword);
            string read = ConnectionString(container, "learning_read", "learning_read_owner", learningReadPassword);
            return new Running(container, write, read);
        }

        internal static async Task MigrateAsync(string connectionString, CancellationToken cancellationToken)
        {
            var options = new DbContextOptionsBuilder<LearningDbContext>()
                .UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention()
                .Options;
            await using var context = new LearningDbContext(options);
            await context.Database.MigrateAsync(cancellationToken);
        }

        internal static ServiceProvider Provider(string connectionString)
        {
            var services = new ServiceCollection();
            services.AddLearningApplication();
            AddOwner(services);
            services.AddLearningPersistence(connectionString);
            return services.BuildServiceProvider();
        }

        internal static async Task PublishCategoryAsync(ServiceProvider provider, CancellationToken cancellationToken)
        {
            await using AsyncServiceScope scope = provider.CreateAsyncScope();
            Result<Slug> slug = Slug.Create("languages");
            if (!slug.IsSuccess)
            {
                throw new InvalidOperationException(slug.Error.Code);
            }

            Result<LocalizedText> name = LocalizedText.Create("Języki", "Languages");
            if (!name.IsSuccess)
            {
                throw new InvalidOperationException(name.Error.Code);
            }

            Result<Category> category = Category.Publish(slug.Value, name.Value, TimeProvider.System);
            if (!category.IsSuccess)
            {
                throw new InvalidOperationException(category.Error.Code);
            }

            await scope.ServiceProvider.GetRequiredService<ICategoryRepository>()
                .AddAsync(category.Value, cancellationToken);
            await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(cancellationToken);
        }

        internal static async Task PublishLessonAsync(ServiceProvider provider, CancellationToken cancellationToken)
        {
            await PublishCategoryAsync(provider, cancellationToken);
            await using AsyncServiceScope scope = provider.CreateAsyncScope();
            IServiceProvider services = scope.ServiceProvider;
            Result<Guid> technology = await services.GetRequiredService<PublishTechnologyHandler>().HandleAsync(
                new PublishTechnologyCommand("dotnet", "languages", "C#", "C#"),
                cancellationToken);
            if (!technology.IsSuccess)
            {
                throw new InvalidOperationException(technology.Error.Code);
            }

            Result<Guid> course = await services.GetRequiredService<PublishCourseHandler>().HandleAsync(
                new PublishCourseCommand("basics", "dotnet", "Podstawy", "Basics", "public"),
                cancellationToken);
            if (!course.IsSuccess)
            {
                throw new InvalidOperationException(course.Error.Code);
            }

            Result<Guid> lesson = await services.GetRequiredService<PublishLessonHandler>().HandleAsync(
                new PublishLessonCommand("intro", "basics", "Wstęp", "Intro", "# Tytuł", "# Title", "public", 0, null),
                cancellationToken);
            if (!lesson.IsSuccess)
            {
                throw new InvalidOperationException(lesson.Error.Code);
            }
        }

        internal static async Task<long> CountLessonsAsync(string connectionString, CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(
                """
                SELECT COUNT(*)
                FROM information_schema.tables
                WHERE table_schema = 'public' AND table_name = 'lessons'
                """,
                connection);
            object? scalar = await command.ExecuteScalarAsync(cancellationToken);
            if (scalar is not long count)
            {
                throw new InvalidOperationException("Brak liczby tabel.");
            }

            return count;
        }

        internal static async Task<long> CountProgressAsync(string connectionString, CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand(
                """
                SELECT COUNT(*)
                FROM student_progress
                WHERE student_id = 'student' AND lesson_slug = 'intro'
                """,
                connection);
            object? scalar = await command.ExecuteScalarAsync(cancellationToken);
            if (scalar is not long count)
            {
                throw new InvalidOperationException("Brak liczby postępów.");
            }

            return count;
        }

        internal static string RepositoryRoot()
        {
            DirectoryInfo? directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null)
            {
                bool manifest = File.Exists(Path.Combine(directory.FullName, "dotnet-tools.json"));
                bool solution = File.Exists(Path.Combine(directory.FullName, "JJDevHub.slnx"));
                if (manifest && solution)
                {
                    return directory.FullName;
                }

                directory = directory.Parent;
            }

            throw new InvalidOperationException("Brak katalogu repozytorium.");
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

        private static string ConnectionString(
            PostgreSqlContainer container,
            string database,
            string username,
            string password)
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

        internal static void AddOwner(IServiceCollection services)
        {
            services.AddSingleton<ICurrentActor, OwnerActor>();
        }

        private sealed class OwnerActor : ICurrentActor
        {
            public string Name => "owner";

            public bool IsOwner => true;

            public bool IsStudent => false;
        }

        internal sealed record Running(PostgreSqlContainer Container, string Write, string Read) : IAsyncDisposable
        {
            public ValueTask DisposeAsync()
            {
                return Container.DisposeAsync();
            }
        }
    }
}