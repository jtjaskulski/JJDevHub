using Confluent.Kafka;

using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Learning.Infrastructure.Health
{
    public sealed class KafkaBrokerCheck(string bootstrapServers) : IHealthCheck
    {
        public Task<HealthCheckResult> CheckHealthAsync(
            HealthCheckContext context,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                using var admin = new AdminClientBuilder(new AdminClientConfig
                {
                    BootstrapServers = bootstrapServers,
                    SocketTimeoutMs = (int)LearningHealthChecks.CheckTimeout.TotalMilliseconds,
                }).Build();
                admin.GetMetadata(LearningHealthChecks.CheckTimeout);
                return Task.FromResult(HealthCheckResult.Healthy());
            }
            catch (KafkaException exception)
            {
                return Task.FromResult(new HealthCheckResult(
                    context.Registration.FailureStatus,
                    exception: exception));
            }
        }
    }
}