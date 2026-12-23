using Cv.Api;
using Cv.Api.Auth;
using Cv.Api.Endpoints;
using Cv.Application;
using Cv.Application.Ports;
using Cv.Infrastructure;
using Cv.Infrastructure.Persistence;
using Cv.Infrastructure.Read;

using JJDevHub.EventStore.Postgres;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
bool memory = builder.Configuration.GetValue("Cv:Memory", false);
string? configuredWrite = builder.Configuration.GetConnectionString("cv-write");
string? configuredRead = builder.Configuration.GetConnectionString("cv-read");
string? writeConnection = null;
string? readConnection = null;
CvAuth.Add(builder);
builder.Services.AddCvApplication();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICorrelationId, HttpCorrelationId>();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<CvExceptionHandler>();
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
        throw new InvalidOperationException("Brak connection stringa cv-write.");
    }

    if (string.IsNullOrWhiteSpace(configuredRead))
    {
        throw new InvalidOperationException("Brak connection stringa cv-read.");
    }

    writeConnection = configuredWrite;
    readConnection = configuredRead;
    builder.Services.AddCvWrite(writeConnection);
    builder.Services.AddCvRead(readConnection);
}
else if (!string.IsNullOrWhiteSpace(configuredRead))
{
    readConnection = configuredRead;
    builder.Services.AddCvRead(readConnection);
}

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddOpenApi();
}

WebApplication app = builder.Build();
if (writeConnection is not null)
{
    await EventStoreSchema.ApplyAsync(writeConnection, CancellationToken.None);
    await CvWriteSchema.ApplyAsync(writeConnection, CancellationToken.None);
}

if (readConnection is not null)
{
    await CvReadSchema.ApplyAsync(readConnection, CancellationToken.None);
}

app.UseExceptionHandler();
app.MapDefaultEndpoints();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

CvAuth.Use(app);
app.MapGet("/version", (IConfiguration configuration) =>
{
    string version = configuration["SERVICE_VERSION"] ?? "";
    return Results.Text(version);
}).AllowAnonymous();
CvEndpoints.Map(app);
SectionEndpoints.Map(app);
await app.RunAsync();

public partial class Program
{
}