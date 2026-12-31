using JJDevHub.EventStore.Postgres;

using News.Api;
using News.Api.Auth;
using News.Api.Endpoints;
using News.Application;
using News.Application.Ports;
using News.Infrastructure;
using News.Infrastructure.Persistence;
using News.Infrastructure.Read;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
bool memory = builder.Configuration.GetValue("News:Memory", false);
string? configuredWrite = builder.Configuration.GetConnectionString("news-write");
string? configuredRead = builder.Configuration.GetConnectionString("news-read");
string? writeConnection = null;
string? readConnection = null;
NewsAuth.Add(builder);
builder.Services.AddNewsApplication();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICorrelationId, HttpCorrelationId>();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<NewsExceptionHandler>();
builder.Services.AddScoped<IdempotencyFilter>();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNameCaseInsensitive = true;
    options.SerializerOptions.RespectRequiredConstructorParameters = true;
});
if (!memory)
{
    if (string.IsNullOrWhiteSpace(configuredWrite))
    {
        throw new InvalidOperationException("Brak connection stringa news-write.");
    }

    if (string.IsNullOrWhiteSpace(configuredRead))
    {
        throw new InvalidOperationException("Brak connection stringa news-read.");
    }

    writeConnection = configuredWrite;
    readConnection = configuredRead;
    builder.Services.AddNewsWrite(writeConnection);
    builder.Services.AddNewsRead(readConnection);
}
else if (!string.IsNullOrWhiteSpace(configuredRead))
{
    readConnection = configuredRead;
    builder.Services.AddNewsRead(readConnection);
}

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddOpenApi();
}

WebApplication app = builder.Build();
if (writeConnection is not null)
{
    await EventStoreSchema.ApplyAsync(writeConnection, CancellationToken.None);
    await NewsWriteSchema.ApplyAsync(writeConnection, CancellationToken.None);
}

if (readConnection is not null)
{
    await NewsReadSchema.ApplyAsync(readConnection, CancellationToken.None);
}

app.UseExceptionHandler();
app.MapDefaultEndpoints();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

NewsAuth.Use(app);
app.MapGet("/version", (IConfiguration configuration) =>
{
    string version = configuration["SERVICE_VERSION"] ?? "";
    return Results.Text(version);
}).AllowAnonymous();
ArticleEndpoints.Map(app);
await app.RunAsync();

public partial class Program
{
}