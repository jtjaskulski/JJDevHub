using Cv.Application.ReadModels;

using Microsoft.Extensions.DependencyInjection;

using Npgsql;

namespace Cv.Infrastructure.Read
{
    public static class CvRead
    {
        public static IServiceCollection AddCvRead(this IServiceCollection services, string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Brak connection stringa cv-read.");
            }

            services.AddSingleton(_ => CreateSource(connectionString));
            services.AddSingleton<ICvQueries, DapperCvQueries>();
            return services;
        }

        private static NpgsqlDataSource CreateSource(string connectionString)
        {
            return NpgsqlDataSource.Create(connectionString);
        }
    }
}