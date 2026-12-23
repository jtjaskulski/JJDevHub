using Confluent.Kafka;

using Contact.Api;
using Contact.Api.Auth;
using Contact.Api.Endpoints;
using Contact.Api.Stream;
using Contact.Application;
using Contact.Application.Ports;
using Contact.Infrastructure;
using Contact.Infrastructure.Persistence;
using Contact.Infrastructure.Read;

using Microsoft.EntityFrameworkCore;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
bool memory = builder.Configuration.GetValue("Contact:Memory", false);
builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
ContactAuth.Add(builder);
builder.Services.AddContactApplication();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICorrelationId, HttpCorrelationId>();
builder.Services.AddProblemDetails();
builder.Services.AddScoped<InquiryIdempotencyFilter>();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNameCaseInsensitive = true;
    options.SerializerOptions.RespectRequiredConstructorParameters = true;
});
builder.Services.AddSingleton(SseSettings.Read(builder.Configuration));
builder.Services.AddSingleton<InquiryStream>();

string? readConnection = null;
if (memory)
{
    builder.Services.AddContactMemory();
}
else
{
    string writeConnection = Required(builder.Configuration.GetConnectionString("contact-write"), "contact-write");
    string read = Required(builder.Configuration.GetConnectionString("contact-read"), "contact-read");
    readConnection = read;
    string? bootstrapValue = builder.Configuration["Kafka:BootstrapServers"];
    if (string.IsNullOrWhiteSpace(bootstrapValue))
    {
        throw new InvalidOperationException("Brak Kafka:BootstrapServers.");
    }

    builder.Services.AddContactPersistence(writeConnection);
    builder.Services.AddContactRead(read);
    builder.Services.AddSingleton(new ConsumerBuilder<string, string>(SseConsumer.CreateConfig(bootstrapValue)).Build());
    builder.Services.AddHostedService(provider => new SseConsumer(
        provider.GetRequiredService<IConsumer<string, string>>(),
        provider.GetRequiredService<InquiryStream>(),
        read,
        provider.GetRequiredService<ILogger<SseConsumer>>()));
}

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddOpenApi();
}

WebApplication app = builder.Build();
if (readConnection is not null)
{
    await using AsyncServiceScope scope = app.Services.CreateAsyncScope();
    ContactDbContext context = scope.ServiceProvider.GetRequiredService<ContactDbContext>();
    await context.Database.MigrateAsync();
    await ContactReadSchema.ApplyAsync(readConnection, CancellationToken.None);
}

app.UseExceptionHandler();
app.MapDefaultEndpoints();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

StreamAccess.Use(app);
ContactAuth.Use(app);
app.MapGet("/version", (IConfiguration configuration) =>
{
    string version = configuration["SERVICE_VERSION"] ?? "";
    return Results.Text(version);
}).AllowAnonymous();
InquiryEndpoints.Map(app);
InboxEndpoints.Map(app);
DeviceEndpoints.Map(app);
await app.RunAsync();

static string Required(string? value, string key)
{
    if (string.IsNullOrWhiteSpace(value))
    {
        throw new InvalidOperationException($"Brak connection stringa {key}.");
    }

    return value;
}

public partial class Program
{
}