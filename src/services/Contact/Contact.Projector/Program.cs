using Confluent.Kafka;

using Contact.Infrastructure.Read;
using Contact.Projector;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
string readConnection = Required(builder.Configuration.GetConnectionString("contact-read"), "contact-read");
string bootstrap = Required(builder.Configuration["Kafka:BootstrapServers"], "Kafka:BootstrapServers");
var settings = new ProjectorSettings(readConnection, bootstrap);
await ContactReadSchema.ApplyAsync(settings.ReadConnectionString, CancellationToken.None);
builder.Services.AddSingleton(new ConsumerBuilder<string, string>(InquiryConsumer.CreateConfig(settings.BootstrapServers)).Build());
builder.Services.AddHostedService(provider => new InquiryConsumer(
    provider.GetRequiredService<IConsumer<string, string>>(),
    settings.ReadConnectionString,
    provider.GetRequiredService<ILogger<InquiryConsumer>>()));
await builder.Build().RunAsync();

static string Required(string? value, string key)
{
    if (string.IsNullOrWhiteSpace(value))
    {
        throw new InvalidOperationException($"Brak {key}.");
    }

    return value;
}
