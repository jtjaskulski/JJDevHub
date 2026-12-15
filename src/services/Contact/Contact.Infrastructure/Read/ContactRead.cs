using Contact.Application.ReadModels;

using Microsoft.Extensions.DependencyInjection;

using Npgsql;

namespace Contact.Infrastructure.Read
{
    public static class ContactRead
    {
        public static IServiceCollection AddContactRead(this IServiceCollection services, string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Brak connection stringa contact-read.");
            }

            services.AddSingleton(_ => CreateSource(connectionString));
            services.AddSingleton<IInquiryLists, DapperInquiryLists>();
            return services;
        }

        private static NpgsqlDataSource CreateSource(string connectionString)
        {
            return NpgsqlDataSource.Create(connectionString);
        }
    }
}
