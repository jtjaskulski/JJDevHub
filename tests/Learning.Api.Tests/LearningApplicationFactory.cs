using JJDevHub.Testing;

using Learning.Application.Ports;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Learning.Api.Tests
{
    public sealed class LearningApplicationFactory : WebApplicationFactory<Program>
    {
        private const string DummyConnection = "Host=127.0.0.1;Port=1;Database=learning_write;Username=learning;Password=learning";

        private readonly string _connectionString;
        private readonly string? _readConnection;
        private readonly string _environment;
        private readonly bool _migrate;
        private readonly MemoryCourseRepository? _courses;
        private readonly MemoryUnitOfWork? _unitOfWork;

        private LearningApplicationFactory(
            string connectionString,
            string? readConnection,
            string environment,
            bool migrate,
            MemoryCourseRepository? courses,
            MemoryUnitOfWork? unitOfWork)
        {
            _connectionString = connectionString;
            _readConnection = readConnection;
            _environment = environment;
            _migrate = migrate;
            _courses = courses;
            _unitOfWork = unitOfWork;
        }

        public SqlLog Sql { get; } = new();

        public static LearningApplicationFactory InMemory(
            MemoryCourseRepository courses,
            MemoryUnitOfWork unitOfWork)
        {
            return InMemory(courses, unitOfWork, "Development");
        }

        public static LearningApplicationFactory InMemory(
            MemoryCourseRepository courses,
            MemoryUnitOfWork unitOfWork,
            string environment)
        {
            return new LearningApplicationFactory(DummyConnection, null, environment, false, courses, unitOfWork);
        }

        public static LearningApplicationFactory Production()
        {
            return new LearningApplicationFactory(DummyConnection, null, "Production", false, null, null);
        }

        public static LearningApplicationFactory Postgres(string connectionString, string readConnection)
        {
            return new LearningApplicationFactory(connectionString, readConnection, "Development", true, null, null);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(_environment);
            builder.UseSetting("ConnectionStrings:learning-write", _connectionString);
            if (!string.IsNullOrWhiteSpace(_readConnection))
            {
                builder.UseSetting("ConnectionStrings:learning-read", _readConnection);
                builder.ConfigureLogging(logging => logging.AddFilter("Npgsql", LogLevel.Debug));
                builder.ConfigureServices(services => services.AddSingleton<ILoggerProvider>(Sql));
            }

            builder.UseSetting("Learning:MigrateOnStartup", _migrate ? "true" : "false");
            builder.UseSetting("Auth:Authority", JwksStub.Shared.Authority);

            if (_courses is null || _unitOfWork is null)
            {
                return;
            }

            MemoryCourseRepository courses = _courses;
            MemoryUnitOfWork unitOfWork = _unitOfWork;
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ICourseRepository>();
                services.AddSingleton(courses);
                services.AddSingleton<ICourseRepository>(provider => provider.GetRequiredService<MemoryCourseRepository>());
                services.RemoveAll<IUnitOfWork>();
                services.AddSingleton<IUnitOfWork>(unitOfWork);
                services.RemoveAll<ITechnologyRepository>();
                services.AddSingleton(MemoryTechnologyRepository.WithDotNet());
                services.AddSingleton<ITechnologyRepository>(provider => provider.GetRequiredService<MemoryTechnologyRepository>());
                services.RemoveAll<IIdempotencyStore>();
                services.AddSingleton<IIdempotencyStore, MemoryIdempotencyStore>();
            });
        }
    }
}