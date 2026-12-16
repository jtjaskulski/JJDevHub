using Contact.Application.Ports;
using Contact.Infrastructure.Adapters;
using Contact.Infrastructure.Persistence;

using EFCore.NamingConventions;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Contact.Infrastructure
{
    public static class ContactPersistence
    {
        public static IServiceCollection AddContactPersistence(this IServiceCollection services, string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Brak connection stringa contact-write.");
            }

            services.AddDbContext<ContactDbContext>(options =>
            {
                options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention();
            });
            services.AddScoped<EfInquiryRepository>();
            services.AddScoped<IStudentInquiryRepository>(provider => provider.GetRequiredService<EfInquiryRepository>());
            services.AddScoped<IRecruiterInquiryRepository>(provider => provider.GetRequiredService<EfInquiryRepository>());
            services.AddScoped<IOutbox, EfOutbox>();
            services.AddScoped<IUnitOfWork, EfUnitOfWork>();
            services.AddScoped<IIdempotencyStore, EfIdempotencyStore>();
            services.AddScoped<IDeviceTokens, EfDeviceTokens>();
            services.AddScoped<IPushDeliveries, EfPushDeliveries>();
            return services;
        }
    }
}