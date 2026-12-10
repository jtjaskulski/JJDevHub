using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Learning.Infrastructure.Telemetry
{
    public static class LearningTelemetryHost
    {
        public static IHostApplicationBuilder AddLearningTelemetry(this IHostApplicationBuilder builder)
        {
            builder.Logging.AddOpenTelemetry(logging =>
            {
                logging.IncludeFormattedMessage = true;
                logging.IncludeScopes = true;
            });

            IOpenTelemetryBuilder telemetry = builder.Services.AddOpenTelemetry()
                .ConfigureResource(resource => AddServiceResource(resource, builder.Configuration))
                .WithTracing(tracing => tracing.AddSource(LearningTelemetry.Name))
                .WithMetrics(metrics => metrics.AddMeter(LearningTelemetry.Name));

            if (!string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
            {
                telemetry.UseOtlpExporter();
            }

            return builder;
        }

        private static void AddServiceResource(ResourceBuilder resource, IConfiguration configuration)
        {
            string? serviceName = configuration["OTEL_SERVICE_NAME"];
            string? serviceVersion = configuration["SERVICE_VERSION"];
            string? version = string.IsNullOrWhiteSpace(serviceVersion) ? null : serviceVersion;
            if (!string.IsNullOrWhiteSpace(serviceName))
            {
                resource.AddService(serviceName, serviceVersion: version);
                return;
            }

            if (version is null)
            {
                return;
            }

            resource.AddAttributes(
            [
                new KeyValuePair<string, object>("service.version", version),
            ]);
        }
    }
}
