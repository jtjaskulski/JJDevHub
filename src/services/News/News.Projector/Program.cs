using Confluent.Kafka;

using News.Infrastructure.Persistence;
using News.Projector;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
string readConnection = Required(builder.Configuration.GetConnectionString("news-read"), "news-read");
string bootstrap = Required(builder.Configuration["Kafka:BootstrapServers"], "Kafka:BootstrapServers");
await NewsReadSchema.ApplyAsync(readConnection, CancellationToken.None);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(new ConsumerBuilder<string, string>(new ConsumerConfig
{
    BootstrapServers = bootstrap,
    GroupId = NewsReadSchema.ConsumerName,
    ClientId = NewsReadSchema.ConsumerName,
    EnableAutoCommit = false,
    EnableAutoOffsetStore = false,
    AutoOffsetReset = AutoOffsetReset.Earliest,
    AllowAutoCreateTopics = false,
}).Build());
builder.Services.AddSingleton(new ProducerBuilder<string, string>(new ProducerConfig
{
    BootstrapServers = bootstrap,
    Acks = Acks.All,
    EnableIdempotence = true,
    AllowAutoCreateTopics = false,
    ClientId = NewsReadSchema.ConsumerName,
}).Build());
builder.Services.AddHostedService(provider => new ArticleConsumer(
    provider.GetRequiredService<IConsumer<string, string>>(),
    provider.GetRequiredService<IProducer<string, string>>(),
    readConnection,
    provider.GetRequiredService<ILogger<ArticleConsumer>>()));
await builder.Build().RunAsync();

static string Required(string? value, string key)
{
    if (string.IsNullOrWhiteSpace(value))
    {
        throw new InvalidOperationException($"Brak {key}.");
    }

    return value;
}