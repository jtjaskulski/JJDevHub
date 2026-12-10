using EFCore.NamingConventions;

using Identity.Application.Ports;
using Identity.Infrastructure.Adapters;
using Identity.Infrastructure.Persistence.Interceptors;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Identity.Infrastructure.Persistence
{
    public static class IdentityPersistence
    {
        public static IServiceCollection AddIdentityPersistence(
            this IServiceCollection services,
            string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Brak connection stringa identity-write.");
            }

            services.AddSingleton<VersionInterceptor>();
            services.AddDbContext<IdentityDbContext>((serviceProvider, options) =>
            {
                options.UseNpgsql(connectionString)
                    .UseSnakeCaseNamingConvention()
                    .UseOpenIddict()
                    .AddInterceptors(serviceProvider.GetRequiredService<VersionInterceptor>());
            });
            services.AddScoped<IAccountRepository, EfAccountRepository>();
            services.AddScoped<IInviteRepository, EfInviteRepository>();
            services.AddScoped<IUnitOfWork, EfUnitOfWork>();
            return services;
        }
    }
}