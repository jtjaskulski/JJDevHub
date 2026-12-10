using Learning.Application.ReadModels;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Npgsql;

namespace Learning.Infrastructure.Read
{
    public static class LearningRead
    {
        public static IServiceCollection AddLearningRead(this IServiceCollection services, string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Brak connection stringa learning-read.");
            }

            services.AddSingleton(serviceProvider => CreateSource(connectionString, serviceProvider.GetService<ILoggerFactory>()));
            services.AddSingleton<IReadQueries, DapperReadQueries>();
            return services;
        }

        private static NpgsqlDataSource CreateSource(string connectionString, ILoggerFactory? loggerFactory)
        {
            var source = new NpgsqlDataSourceBuilder(connectionString);
            if (loggerFactory is not null)
            {
                source.UseLoggerFactory(loggerFactory);
            }

            return source.Build();
        }
    }
}