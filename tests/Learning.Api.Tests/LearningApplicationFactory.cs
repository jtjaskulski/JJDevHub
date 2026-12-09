using Learning.Application.Ports;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Learning.Api.Tests
{
    public sealed class LearningApplicationFactory : WebApplicationFactory<Program>
    {
        private const string DummyConnection = "Host=127.0.0.1;Port=1;Database=learning_write;Username=learning;Password=learning";

        private readonly string _connectionString;
        private readonly string _environment;
        private readonly bool _migrate;
        private readonly bool? _writesEnabled;
        private readonly MemoryCourseRepository? _courses;
        private readonly MemoryUnitOfWork? _unitOfWork;

        private LearningApplicationFactory(
            string connectionString,
            string environment,
            bool migrate,
            bool? writesEnabled,
            MemoryCourseRepository? courses,
            MemoryUnitOfWork? unitOfWork)
        {
            _connectionString = connectionString;
            _environment = environment;
            _migrate = migrate;
            _writesEnabled = writesEnabled;
            _courses = courses;
            _unitOfWork = unitOfWork;
        }

        public static LearningApplicationFactory InMemory(
            MemoryCourseRepository courses,
            MemoryUnitOfWork unitOfWork,
            bool writesEnabled)
        {
            string environment = writesEnabled ? "Development" : "Production";
            return InMemory(courses, unitOfWork, writesEnabled, environment);
        }

        public static LearningApplicationFactory InMemory(
            MemoryCourseRepository courses,
            MemoryUnitOfWork unitOfWork,
            bool writesEnabled,
            string environment)
        {
            return new LearningApplicationFactory(DummyConnection, environment, false, writesEnabled, courses, unitOfWork);
        }

        public static LearningApplicationFactory Production()
        {
            return new LearningApplicationFactory(DummyConnection, "Production", false, false, null, null);
        }

        public static LearningApplicationFactory Postgres(string connectionString)
        {
            return new LearningApplicationFactory(connectionString, "Development", true, true, null, null);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(_environment);
            builder.UseSetting("ConnectionStrings:learning-write", _connectionString);
            builder.UseSetting("Learning:MigrateOnStartup", _migrate ? "true" : "false");
            if (_writesEnabled is bool enabled)
            {
                builder.UseSetting("Learning:WritesEnabled", enabled ? "true" : "false");
            }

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