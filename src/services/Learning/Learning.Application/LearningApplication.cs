using Learning.Application.Ports;
using Learning.Application.UseCases.Handlers;

using Microsoft.Extensions.DependencyInjection;

namespace Learning.Application
{
    public static class LearningApplication
    {
        public static IServiceCollection AddLearningApplication(this IServiceCollection services)
        {
            services.AddSingleton<TimeProvider>(TimeProvider.System);
            services.AddScoped<ICorrelationId, FixedCorrelationId>();
            services.AddScoped<PublishCategoryHandler>();
            services.AddScoped<PublishTechnologyHandler>();
            services.AddScoped<PublishCourseHandler>();
            services.AddScoped<PublishLessonHandler>();
            services.AddScoped<ReviseCourseHandler>();
            services.AddScoped<ReviseLessonHandler>();
            services.AddScoped<CompleteLessonHandler>();
            services.AddScoped<EnrollStudentHandler>();
            services.AddScoped<AskCourseHandler>();
            return services;
        }
    }
}