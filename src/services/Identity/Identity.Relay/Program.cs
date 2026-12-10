using Identity.Application;
using Identity.Application.Ports;
using Identity.Application.UseCases.Handlers;
using Identity.Infrastructure.Adapters;
using Identity.Infrastructure.Messaging;
using Identity.Infrastructure.Persistence;
using Identity.Relay;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
string connectionString = Required(builder.Configuration.GetConnectionString("identity-write"), "identity-write");
string bootstrap = Required(builder.Configuration["Kafka:BootstrapServers"], "Kafka:BootstrapServers");
int pollIntervalMs = builder.Configuration.GetValue("Relay:PollIntervalMs", 500);
if (pollIntervalMs < 1)
{
    throw new InvalidOperationException("Zły Relay:PollIntervalMs.");
}

builder.Services.AddIdentityApplication();
builder.Services.AddIdentityPersistence(connectionString);
builder.Services.AddSingleton<IOutboxReader>(_ => new PostgresOutboxReader(connectionString));
builder.Services.AddSingleton(KafkaProducerFactory.Create(bootstrap));
builder.Services.AddSingleton<IOutboxProducer, KafkaOutboxProducer>();
builder.Services.AddSingleton(KafkaConsumerFactory.Create(bootstrap, CompleteRegistrationHandler.ConsumerName));
builder.Services.AddSingleton<IdentityOutboxPublisher>();
builder.Services.AddHostedService(serviceProvider => new OutboxPublishLoop(
    serviceProvider.GetRequiredService<IdentityOutboxPublisher>(),
    serviceProvider.GetRequiredService<ILogger<OutboxPublishLoop>>(),
    TimeSpan.FromMilliseconds(pollIntervalMs)));
builder.Services.AddHostedService<RegistrationResultConsumer>();
builder.Services.AddHostedService<RegistrationTimeoutLoop>();
await builder.Build().RunAsync();

static string Required(string? value, string key)
{
    if (string.IsNullOrWhiteSpace(value))
    {
        throw new InvalidOperationException($"Brak {key}.");
    }

    return value;
}
