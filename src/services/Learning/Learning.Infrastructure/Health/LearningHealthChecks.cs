using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Learning.Infrastructure.Health
{
    public static class LearningHealthChecks
    {
        public const string SelfName = "self";

        public const string WriteName = "learning-write";

        public const string ReadName = "learning-read";

        public const string KafkaName = "kafka";

        public const string LiveTag = "live";

        public const string ReadyTag = "ready";

        public static readonly TimeSpan CheckTimeout = TimeSpan.FromSeconds(2);

        public static void AddSelf(IServiceCollection services)
        {
            services.AddHealthChecks().AddCheck(SelfName, static () => HealthCheckResult.Healthy(), [LiveTag]);
        }

        public static void AddWrite(IServiceCollection services, string connectionString)
        {
            Require(connectionString, "learning-write");
            services.AddHealthChecks().AddNpgSql(
                connectionString,
                healthQuery: "SELECT 1",
                name: WriteName,
                tags: [ReadyTag],
                timeout: CheckTimeout);
        }

        public static void AddRead(IServiceCollection services, string connectionString)
        {
            Require(connectionString, "learning-read");
            services.AddHealthChecks().AddNpgSql(
                connectionString,
                healthQuery: "SELECT 1",
                name: ReadName,
                tags: [ReadyTag],
                timeout: CheckTimeout);
        }

        public static void AddKafka(IServiceCollection services, string bootstrapServers)
        {
            if (string.IsNullOrWhiteSpace(bootstrapServers))
            {
                throw new InvalidOperationException("Brak Kafka:BootstrapServers.");
            }

            services.AddHealthChecks().Add(new HealthCheckRegistration(
                KafkaName,
                _ => new KafkaBrokerCheck(bootstrapServers),
                failureStatus: null,
                tags: [ReadyTag],
                timeout: CheckTimeout));
        }

        public static void AddProbe(IServiceCollection services, IConfiguration configuration)
        {
            services.AddHostedService(serviceProvider => ProbeHost.Create(serviceProvider, configuration));
        }

        private static void Require(string connectionString, string name)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException($"Brak connection stringa {name}.");
            }
        }
    }
}