using Confluent.Kafka;

using Contact.Application.Ports;
using Contact.Application.UseCases.Handlers;
using Contact.Infrastructure;
using Contact.Infrastructure.Persistence;
using Contact.Infrastructure.Push;
using Contact.Push;

using Microsoft.Extensions.DependencyInjection;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
string writeConnection = Required(builder.Configuration.GetConnectionString("contact-write"), "contact-write");
string bootstrap = Required(builder.Configuration["Kafka:BootstrapServers"], "Kafka:BootstrapServers");
bool enabled = builder.Configuration.GetValue("Push:Enabled", false);
var settings = new PushHostSettings(writeConnection, bootstrap, enabled);
ServiceAccount? account = PushStartup.RequireAccount(settings.Enabled, builder.Configuration["FCM_SERVICE_ACCOUNT_JSON"]);
await ContactWriteSchema.ApplyAsync(settings.WriteConnectionString, CancellationToken.None);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IPushLog, PushLog>();
builder.Services.AddContactPersistence(settings.WriteConnectionString);
builder.Services.AddSingleton<IFcmSender>(provider => new FcmSender(
    new SocketsHttpHandler(),
    account,
    settings.Enabled,
    provider.GetRequiredService<IPushLog>(),
    provider.GetRequiredService<TimeProvider>()));
builder.Services.AddScoped<DeliverPushHandler>();
builder.Services.AddSingleton(new ConsumerBuilder<string, string>(PushConsumer.CreateConfig(settings.BootstrapServers)).Build());
builder.Services.AddHostedService(provider => new PushConsumer(
    provider.GetRequiredService<IConsumer<string, string>>(),
    provider.GetRequiredService<IServiceScopeFactory>(),
    provider.GetRequiredService<ILogger<PushConsumer>>()));
await builder.Build().RunAsync();

static string Required(string? value, string key)
{
    if (string.IsNullOrWhiteSpace(value))
    {
        throw new InvalidOperationException($"Brak {key}.");
    }

    return value;
}