using Contact.Application.Ports;
using Contact.Application.ReadModels;
using Contact.Infrastructure.Memory;

using Microsoft.Extensions.DependencyInjection;

namespace Contact.Infrastructure
{
    public static class ContactMemory
    {
        public static IServiceCollection AddContactMemory(this IServiceCollection services)
        {
            services.AddSingleton<MemoryInquiryStore>();
            services.AddSingleton<IStudentInquiryRepository>(provider => provider.GetRequiredService<MemoryInquiryStore>());
            services.AddSingleton<IRecruiterInquiryRepository>(provider => provider.GetRequiredService<MemoryInquiryStore>());
            services.AddSingleton<MemoryOutbox>();
            services.AddSingleton<IOutbox>(provider => provider.GetRequiredService<MemoryOutbox>());
            services.AddSingleton<MemoryUnitOfWork>();
            services.AddSingleton<IUnitOfWork>(provider => provider.GetRequiredService<MemoryUnitOfWork>());
            services.AddSingleton<IIdempotencyStore, MemoryIdempotencyStore>();
            services.AddSingleton<MemoryInquiryLists>();
            services.AddSingleton<IInquiryLists>(provider => provider.GetRequiredService<MemoryInquiryLists>());
            services.AddSingleton<IDeviceTokens, MemoryDeviceTokens>();
            return services;
        }
    }
}