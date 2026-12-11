using Learning.Application.Ports;
using Learning.Infrastructure.Adapters;
using Learning.Infrastructure.Health;
using Learning.Infrastructure.Messaging;
using Learning.Infrastructure.Telemetry;
using Learning.Relay;

using Microsoft.Extensions.DependencyInjection.Extensions;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
string connectionString = Required(
    builder.Configuration.GetConnectionString("learning-write"),
    "learning-write");
string bootstrap = Required(builder.Configuration["Kafka:BootstrapServers"], "Kafka:BootstrapServers");
int pollIntervalMs = builder.Configuration.GetValue("Relay:PollIntervalMs", 500);
if (pollIntervalMs < 1)
{
    throw new InvalidOperationException("Zły Relay:PollIntervalMs.");
}

RelayResilienceOptions resilience = RelayResilienceOptions.Read(builder.Configuration);
builder.AddLearningTelemetry();
builder.Services.TryAddSingleton(TimeProvider.System);
LearningHealthChecks.AddSelf(builder.Services);
LearningHealthChecks.AddWrite(builder.Services, connectionString);
builder.Services.AddSingleton<IOutboxReader>(_ => new PostgresOutboxReader(connectionString));
builder.Services.AddLearningRelayMessaging(bootstrap);
LearningHealthChecks.AddProbe(builder.Services, builder.Configuration);
builder.Services.AddSingleton(serviceProvider => new PublishResilience(
    resilience,
    serviceProvider.GetRequiredService<TimeProvider>()));
builder.Services.AddHostedService(serviceProvider => new OutboxPublisher(
    serviceProvider.GetRequiredService<IOutboxReader>(),
    serviceProvider.GetRequiredService<IOutboxProducer>(),
    serviceProvider.GetRequiredService<PublishResilience>(),
    serviceProvider.GetRequiredService<TimeProvider>(),
    serviceProvider.GetRequiredService<ILogger<OutboxPublisher>>(),
    TimeSpan.FromMilliseconds(pollIntervalMs)));
await builder.Build().RunAsync();

static string Required(string? value, string key)
{
    if (string.IsNullOrWhiteSpace(value))
    {
        throw new InvalidOperationException($"Brak {key}.");
    }

    return value;
}