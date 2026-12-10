using Learning.Api;
using Learning.Api.Endpoints;
using Learning.Application;
using Learning.Application.Ports;
using Learning.Infrastructure.Persistence;
using Learning.Infrastructure.Read;

using Microsoft.EntityFrameworkCore;

using Scalar.AspNetCore;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
AddLearning(builder);

if (IsMigrate(args))
{
    await using WebApplication host = builder.Build();
    await MigrateAsync(host, CancellationToken.None);
    return;
}

WebApplication app = builder.Build();
if (app.Environment.IsDevelopment() && MigrateOnStartup(app.Configuration))
{
    await MigrateAsync(app, CancellationToken.None);
}

await ApplyReadSchemaAsync(app, CancellationToken.None);

app.UseExceptionHandler();
app.MapDefaultEndpoints();
app.Use(async (context, next) =>
{
    LearningWriteGate gate = context.RequestServices.GetRequiredService<LearningWriteGate>();
    if (!gate.Enabled && IsWrite(context.Request.Method))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    await next(context);
});
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

LearningEndpoints.Map(app);
await app.RunAsync();

static bool IsWrite(string method)
{
    return HttpMethods.IsPost(method) || HttpMethods.IsPut(method) || HttpMethods.IsPatch(method);
}

static bool IsMigrate(string[] args)
{
    foreach (string arg in args)
    {
        if (arg == "migrate")
        {
            return true;
        }
    }

    return false;
}

static void AddLearning(WebApplicationBuilder builder)
{
    string? connectionString = builder.Configuration.GetConnectionString("learning-write");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException("Brak connection stringa learning-write.");
    }

    builder.Services.AddLearningApplication();
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<ICorrelationId, HttpCorrelationId>();
    builder.Services.AddLearningPersistence(connectionString);
    string? readConnection = builder.Configuration.GetConnectionString("learning-read");
    if (!string.IsNullOrWhiteSpace(readConnection))
    {
        builder.Services.AddLearningRead(readConnection);
    }
    builder.Services.ConfigureHttpJsonOptions(options =>
    {
        options.SerializerOptions.RespectRequiredConstructorParameters = true;
    });
    builder.Services.Configure<RouteHandlerOptions>(options =>
    {
        options.ThrowOnBadRequest = true;
    });
    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<LearningExceptionHandler>();
    builder.Services.AddSingleton(new LearningWriteGate(WritesEnabled(builder)));
    builder.Services.AddScoped<WritesEnabledFilter>();
    builder.Services.AddScoped<IdempotencyFilter>();
    if (builder.Environment.IsDevelopment())
    {
        builder.Services.AddOpenApi();
    }
}

static bool WritesEnabled(WebApplicationBuilder builder)
{
    bool? configured = builder.Configuration.GetValue<bool?>("Learning:WritesEnabled");
    if (configured is bool value)
    {
        return value;
    }

    return builder.Environment.IsDevelopment();
}

static bool MigrateOnStartup(IConfiguration configuration)
{
    return configuration.GetValue("Learning:MigrateOnStartup", true);
}

static async Task ApplyReadSchemaAsync(WebApplication app, CancellationToken cancellationToken)
{
    string? read = app.Configuration.GetConnectionString("learning-read");
    if (string.IsNullOrWhiteSpace(read))
    {
        return;
    }

    await ReadSchema.ApplyAsync(read, cancellationToken);
}

static async Task MigrateAsync(WebApplication app, CancellationToken cancellationToken)
{
    await using AsyncServiceScope scope = app.Services.CreateAsyncScope();
    LearningDbContext context = scope.ServiceProvider.GetRequiredService<LearningDbContext>();
    await context.Database.MigrateAsync(cancellationToken);
}

public partial class Program
{
}