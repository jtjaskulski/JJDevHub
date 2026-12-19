using Contact.Application.UseCases.Handlers;

using Microsoft.Extensions.DependencyInjection;

namespace Contact.Application
{
    public static class ContactApplication
    {
        public static IServiceCollection AddContactApplication(this IServiceCollection services)
        {
            services.AddSingleton(TimeProvider.System);
            services.AddScoped<ReceiveStudentInquiryHandler>();
            services.AddScoped<ReceiveRecruiterInquiryHandler>();
            services.AddScoped<RegisterDeviceHandler>();
            services.AddScoped<RemoveDeviceHandler>();
            return services;
        }
    }
}