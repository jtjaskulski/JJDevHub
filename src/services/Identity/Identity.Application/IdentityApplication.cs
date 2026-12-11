using Identity.Application.UseCases.Handlers;
using Identity.Domain;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Identity.Application
{
    public static class IdentityApplication
    {
        public static IServiceCollection AddIdentityApplication(this IServiceCollection services)
        {
            services.AddSingleton(TimeProvider.System);
            services.AddSingleton(new PasswordHasher<Account>());
            services.AddScoped<SeedOwnerHandler>();
            services.AddScoped<IssueInviteHandler>();
            services.AddScoped<AuthenticateAccountHandler>();
            services.AddScoped<RegisterStudentHandler>();
            services.AddScoped<CompleteRegistrationHandler>();
            services.AddScoped<GetRegistrationHandler>();
            return services;
        }
    }
}