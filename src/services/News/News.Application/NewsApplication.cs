using Microsoft.Extensions.DependencyInjection;

using News.Application.Ports;
using News.Application.UseCases.Handlers;

namespace News.Application
{
    public static class NewsApplication
    {
        public static IServiceCollection AddNewsApplication(this IServiceCollection services)
        {
            services.AddSingleton(TimeProvider.System);
            services.AddScoped<ICorrelationId, FixedCorrelationId>();
            services.AddScoped<ArticleRecorder>();
            services.AddScoped<CreateArticleHandler>();
            services.AddScoped<ReviseArticleHandler>();
            services.AddScoped<PublishArticleHandler>();
            return services;
        }
    }
}