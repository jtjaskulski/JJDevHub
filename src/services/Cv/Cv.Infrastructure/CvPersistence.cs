using Cv.Application.Ports;
using Cv.Infrastructure.Persistence;

using JJDevHub.Audit;
using JJDevHub.EventStore;
using JJDevHub.EventStore.Postgres;

using Microsoft.Extensions.DependencyInjection;

namespace Cv.Infrastructure
{
    public static class CvPersistence
    {
        public static IServiceCollection AddCvWrite(this IServiceCollection services, string connectionString)
        {
            services.AddSingleton(new PostgresEventStore(connectionString));
            services.AddScoped(_ => new CvWrite(connectionString));
            services.AddScoped<IUnitOfWork, CvUnitOfWork>();
            services.AddScoped<IEventStore, CvEventStore>();
            services.AddScoped<ISectionIndex, NpgsqlSectionIndex>();
            services.AddScoped<IOutbox, NpgsqlOutbox>();
            services.AddScoped<IAuditLog, NpgsqlAuditLog>();
            services.AddScoped<IIdempotencyStore, NpgsqlIdempotencyStore>();
            return services;
        }
    }
}