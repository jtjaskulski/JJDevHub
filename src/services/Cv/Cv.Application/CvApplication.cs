using Cv.Application.Ports;
using Cv.Application.UseCases.Handlers;

using Microsoft.Extensions.DependencyInjection;

namespace Cv.Application
{
    public static class CvApplication
    {
        public static IServiceCollection AddCvApplication(this IServiceCollection services)
        {
            services.AddSingleton(TimeProvider.System);
            services.AddScoped<ICorrelationId, FixedCorrelationId>();
            services.AddScoped<SectionRecorder>();
            services.AddScoped<CreateSectionHandler>();
            services.AddScoped<ReviseSectionHandler>();
            services.AddScoped<RemoveSkillHandler>();
            return services;
        }
    }
}