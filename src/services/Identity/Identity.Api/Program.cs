using Identity.Api;
using Identity.Api.Endpoints;
using Identity.Application;
using Identity.Infrastructure.OpenIddict;
using Identity.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

using Scalar.AspNetCore;

if (IsSeed(args))
{
    Environment.ExitCode = await SeedAsync(args);
    return;
}

if (IsMigrate(args))
{
    await MigrateCommandAsync(args);
    return;
}

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
AddIdentity(builder, server: true);
WebApplication app = builder.Build();
if (app.Environment.IsDevelopment() && MigrateOnStartup(app.Configuration))
{
    await MigrateAsync(app, CancellationToken.None);
}

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.MapDefaultEndpoints();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

LoginEndpoints.Map(app);
AuthorizeEndpoints.Map(app);
if (WritesEnabled(app.Configuration, app.Environment))
{
    InviteEndpoints.Map(app);
}

await app.RunAsync();

static async Task<int> SeedAsync(string[] args)
{
    var environment = new ProcessOwnerEnvironment();
    if (environment.Read() is null)
    {
        Console.Error.WriteLine("Brak OWNER_EMAIL albo OWNER_PASSWORD.");
        return 1;
    }

    WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
    builder.AddServiceDefaults();
    AddIdentity(builder, server: false);
    await using WebApplication host = builder.Build();
    await MigrateAsync(host, CancellationToken.None);
    ILogger logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Identity.Api.SeedOwner");
    return await SeedOwnerCommandLine.RunAsync(environment, host.Services, logger, CancellationToken.None);
}

static async Task MigrateCommandAsync(string[] args)
{
    WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
    builder.AddServiceDefaults();
    AddIdentity(builder, server: false);
    await using WebApplication host = builder.Build();
    await MigrateAsync(host, CancellationToken.None);
}

static bool IsSeed(string[] args)
{
    return HasArgument(args, "seed-owner");
}

static bool IsMigrate(string[] args)
{
    return HasArgument(args, "migrate");
}

static bool HasArgument(string[] args, string name)
{
    foreach (string arg in args)
    {
        if (arg == name)
        {
            return true;
        }
    }

    return false;
}

static void AddIdentity(WebApplicationBuilder builder, bool server)
{
    string? connectionString = builder.Configuration.GetConnectionString("identity-write");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException("Brak connection stringa identity-write.");
    }

    builder.Services.AddIdentityApplication();
    builder.Services.AddIdentityPersistence(connectionString);
    if (server)
    {
        LoginEndpoints.Add(builder.Services);
        builder.Services.AddIdentityOpenIddict(builder.Environment, builder.Configuration);
    }

    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<IdentityExceptionHandler>();
    builder.Services.AddSingleton<IOwnerEnvironment, ProcessOwnerEnvironment>();
    if (builder.Environment.IsDevelopment())
    {
        builder.Services.AddOpenApi();
    }
}

static bool WritesEnabled(IConfiguration configuration, IHostEnvironment environment)
{
    bool? configured = configuration.GetValue<bool?>("Identity:WritesEnabled");
    if (configured is bool value)
    {
        return value;
    }

    return environment.IsDevelopment();
}

static bool MigrateOnStartup(IConfiguration configuration)
{
    return configuration.GetValue("Identity:MigrateOnStartup", true);
}

static async Task MigrateAsync(WebApplication app, CancellationToken cancellationToken)
{
    await using AsyncServiceScope scope = app.Services.CreateAsyncScope();
    IdentityDbContext context = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
    await context.Database.MigrateAsync(cancellationToken);
}

public partial class Program
{
}