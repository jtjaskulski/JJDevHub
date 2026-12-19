using JJDevHub.Audit;
using JJDevHub.EventStore;
using JJDevHub.EventStore.Postgres;

using Microsoft.Extensions.DependencyInjection;

using News.Application.Ports;
using News.Infrastructure.Persistence;

namespace News.Infrastructure
{
    public static class NewsPersistence
    {
        public static IServiceCollection AddNewsWrite(this IServiceCollection services, string connectionString)
        {
            services.AddSingleton(new PostgresEventStore(connectionString));
            services.AddScoped(_ => new NewsWrite(connectionString));
            services.AddScoped<IUnitOfWork, NewsUnitOfWork>();
            services.AddScoped<IEventStore, NewsEventStore>();
            services.AddScoped<IArticleIndex, NpgsqlArticleIndex>();
            services.AddScoped<IOutbox, NpgsqlOutbox>();
            services.AddScoped<IAuditLog, NpgsqlAuditLog>();
            services.AddScoped<IIdempotencyStore, NpgsqlIdempotencyStore>();
            return services;
        }
    }
}