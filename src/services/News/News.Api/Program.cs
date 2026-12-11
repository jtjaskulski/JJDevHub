using JJDevHub.EventStore.Postgres;

using News.Api;
using News.Api.Auth;
using News.Api.Endpoints;
using News.Application;
using News.Application.Ports;
using News.Infrastructure;
using News.Infrastructure.Persistence;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
bool memory = builder.Configuration.GetValue("News:Memory", false);
string? configuredWrite = builder.Configuration.GetConnectionString("news-write");
string? writeConnection = null;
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

    writeConnection = configuredWrite;
    builder.Services.AddNewsWrite(writeConnection);
}

WebApplication app = builder.Build();
if (writeConnection is not null)
{
    await EventStoreSchema.ApplyAsync(writeConnection, CancellationToken.None);
    await NewsWriteSchema.ApplyAsync(writeConnection, CancellationToken.None);
}

app.UseExceptionHandler();
app.MapDefaultEndpoints();
NewsAuth.Use(app);
ArticleEndpoints.Map(app);
await app.RunAsync();

public partial class Program
{
}