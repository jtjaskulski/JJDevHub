using Cv.Api;
using Cv.Api.Auth;
using Cv.Api.Endpoints;
using Cv.Application;
using Cv.Application.Ports;
using Cv.Infrastructure;
using Cv.Infrastructure.Persistence;

using JJDevHub.EventStore.Postgres;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
bool memory = builder.Configuration.GetValue("Cv:Memory", false);
string? configuredWrite = builder.Configuration.GetConnectionString("cv-write");
string? writeConnection = null;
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

    writeConnection = configuredWrite;
    builder.Services.AddCvWrite(writeConnection);
}

WebApplication app = builder.Build();
if (writeConnection is not null)
{
    await EventStoreSchema.ApplyAsync(writeConnection, CancellationToken.None);
    await CvWriteSchema.ApplyAsync(writeConnection, CancellationToken.None);
}

app.UseExceptionHandler();
app.MapDefaultEndpoints();
CvAuth.Use(app);
SectionEndpoints.Map(app);
await app.RunAsync();

public partial class Program
{
}