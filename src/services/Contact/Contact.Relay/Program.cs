using Contact.Application.Ports;
using Contact.Infrastructure.Adapters;
using Contact.Infrastructure.Messaging;
using Contact.Relay;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
string connectionString = Required(builder.Configuration.GetConnectionString("contact-write"), "contact-write");
string bootstrap = Required(builder.Configuration["Kafka:BootstrapServers"], "Kafka:BootstrapServers");
int pollIntervalMs = builder.Configuration.GetValue("Relay:PollIntervalMs", 500);
if (pollIntervalMs < 1)
{
    throw new InvalidOperationException("Zły Relay:PollIntervalMs.");
}

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IOutboxReader>(_ => new PostgresOutboxReader(connectionString));
builder.Services.AddSingleton(KafkaProducerFactory.Create(bootstrap));
builder.Services.AddSingleton<IOutboxProducer, KafkaInquiryProducer>();
builder.Services.AddSingleton<ContactOutboxPublisher>();
builder.Services.AddHostedService(provider => new OutboxPublishLoop(
    provider.GetRequiredService<ContactOutboxPublisher>(),
    provider.GetRequiredService<ILogger<OutboxPublishLoop>>(),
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