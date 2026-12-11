using Confluent.Kafka;

using News.Application.Ports;
using News.Infrastructure.Persistence;
using News.Relay;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
string connection = Required(builder.Configuration.GetConnectionString("news-write"), "news-write");
string bootstrap = Required(builder.Configuration["Kafka:BootstrapServers"], "Kafka:BootstrapServers");
int pollMs = builder.Configuration.GetValue("Relay:PollIntervalMs", 500);
if (pollMs < 1)
{
    throw new InvalidOperationException("Zły Relay:PollIntervalMs.");
}

await NewsWriteSchema.ApplyAsync(connection, CancellationToken.None);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IOutboxReader>(_ => new PostgresOutboxReader(connection));
builder.Services.AddSingleton(new ProducerBuilder<string, string>(new ProducerConfig
{
    BootstrapServers = bootstrap,
    Acks = Acks.All,
    EnableIdempotence = true,
    AllowAutoCreateTopics = false,
    ClientId = KafkaOutboxProducer.Name,
}).Build());
builder.Services.AddSingleton<IOutboxProducer, KafkaOutboxProducer>();
builder.Services.AddHostedService(provider => new OutboxPublisher(
    provider.GetRequiredService<IOutboxReader>(),
    provider.GetRequiredService<IOutboxProducer>(),
    provider.GetRequiredService<TimeProvider>(),
    provider.GetRequiredService<ILogger<OutboxPublisher>>(),
    TimeSpan.FromMilliseconds(pollMs)));
await builder.Build().RunAsync();

static string Required(string? value, string key)
{
    if (string.IsNullOrWhiteSpace(value))
    {
        throw new InvalidOperationException($"Brak {key}.");
    }

    return value;
}