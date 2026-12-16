using Learning.Api;
using Learning.Api.Auth;
using Learning.Api.Endpoints;
using Learning.Api.GraphQL;
using Learning.Application;
using Learning.Application.Ports;
using Learning.Infrastructure.Messaging;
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
LearningAuth.Use(app);
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}

LearningEndpoints.Map(app);
AuditEndpoints.Map(app);
LearningGraphQl.Map(app);
await app.RunAsync();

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
    builder.Services.AddScoped<IdempotencyFilter>();
    string? bootstrap = builder.Configuration["Kafka:BootstrapServers"];
    if (!string.IsNullOrWhiteSpace(bootstrap))
    {
        builder.Services.AddSingleton(KafkaConsumerFactory.Create(bootstrap, EnrollmentConsumer.GroupName));
        builder.Services.AddHostedService<EnrollmentConsumer>();
    }

    LearningAuth.Add(builder);
    LearningGraphQl.Add(builder);
    if (builder.Environment.IsDevelopment())
    {
        builder.Services.AddOpenApi();
    }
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