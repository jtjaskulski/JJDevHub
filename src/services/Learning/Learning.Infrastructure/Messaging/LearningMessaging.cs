using Confluent.Kafka;

using Microsoft.Extensions.DependencyInjection;

namespace Learning.Infrastructure.Messaging
{
    public static class LearningMessaging
    {
        public static IServiceCollection AddLearningRelayMessaging(
            this IServiceCollection services,
            string bootstrapServers)
        {
            services.AddSingleton(KafkaProducerFactory.Create(bootstrapServers));
            services.AddSingleton<IOutboxProducer>(serviceProvider =>
                new KafkaOutboxProducer(serviceProvider.GetRequiredService<IProducer<string, string>>()));
            return services;
        }
    }
}