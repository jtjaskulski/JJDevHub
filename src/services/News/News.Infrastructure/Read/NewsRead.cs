using Microsoft.Extensions.DependencyInjection;

using News.Application.ReadModels;

using Npgsql;

namespace News.Infrastructure.Read
{
    public static class NewsRead
    {
        public static IServiceCollection AddNewsRead(this IServiceCollection services, string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Brak connection stringa news-read.");
            }

            services.AddSingleton(_ => CreateSource(connectionString));
            services.AddSingleton<IReadQueries, DapperArticleQueries>();
            return services;
        }

        private static NpgsqlDataSource CreateSource(string connectionString)
        {
            return NpgsqlDataSource.Create(connectionString);
        }
    }
}