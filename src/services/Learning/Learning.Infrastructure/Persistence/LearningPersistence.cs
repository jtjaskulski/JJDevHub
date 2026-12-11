using EFCore.NamingConventions;

using JJDevHub.Audit;

using Learning.Application.Ports;
using Learning.Infrastructure.Adapters;
using Learning.Infrastructure.Health;
using Learning.Infrastructure.Persistence.Interceptors;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Learning.Infrastructure.Persistence
{
    public static class LearningPersistence
    {
        public static IServiceCollection AddLearningPersistence(
            this IServiceCollection services,
            string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Brak connection stringa learning-write.");
            }

            services.AddSingleton<VersionInterceptor>();
            services.AddSingleton<AuditAppendOnlyInterceptor>();
            services.AddSingleton(serviceProvider =>
            {
                ILogger<SlowCommandInterceptor>? logger = serviceProvider.GetService<ILogger<SlowCommandInterceptor>>();
                return new SlowCommandInterceptor(logger ?? NullLogger<SlowCommandInterceptor>.Instance);
            });
            services.AddDbContext<LearningDbContext>((serviceProvider, options) =>
            {
                options.UseNpgsql(connectionString)
                    .UseSnakeCaseNamingConvention()
                    .AddInterceptors(
                        serviceProvider.GetRequiredService<VersionInterceptor>(),
                        serviceProvider.GetRequiredService<AuditAppendOnlyInterceptor>(),
                        serviceProvider.GetRequiredService<SlowCommandInterceptor>());
            });
            services.AddScoped<ICategoryRepository, EfCategoryRepository>();
            services.AddScoped<ITechnologyRepository, EfTechnologyRepository>();
            services.AddScoped<ICourseRepository, EfCourseRepository>();
            services.AddScoped<ILessonRepository, EfLessonRepository>();
            services.AddScoped<IStudentProgressStore, EfStudentProgressStore>();
            services.AddScoped<IUnitOfWork, EfUnitOfWork>();
            services.AddScoped<IIdempotencyStore, EfIdempotencyStore>();
            services.AddScoped<IOutbox, EfOutbox>();
            services.AddScoped<IInbox, EfInbox>();
            services.AddScoped<IWorkScope, EfWorkScope>();
            services.AddScoped<IEnrollmentRepository, EfEnrollmentRepository>();
            services.AddScoped<IAuditLog, EfAuditLog>();
            LearningHealthChecks.AddWrite(services, connectionString);
            return services;
        }
    }
}