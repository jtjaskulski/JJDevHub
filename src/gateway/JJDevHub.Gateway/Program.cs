using JJDevHub.Gateway.Auth;
using JJDevHub.Gateway.Security;
using JJDevHub.Gateway.Stream;
using JJDevHub.Gateway.Versions;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
GatewayAuth.Add(builder);
GatewayHardening.Add(builder);

builder.Services
    .AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddServiceDiscoveryDestinationResolver();

#pragma warning disable EXTEXP0001
builder.Services
    .AddHttpClient(VersionReport.HttpClientName, client =>
    {
        client.Timeout = TimeSpan.FromSeconds(2);
    })
    .RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddOpenApi();
}

var app = builder.Build();

GatewayHardening.UseTransport(app);
GatewayAuth.UseAuthentication(app);
GatewayHardening.UseLimiter(app);
app.MapDefaultEndpoints();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

GatewayAuth.UseAuthorization(app);
InquiryStreamForwarding.Use(app);

app.MapGet("/version", (IConfiguration configuration) =>
{
    string version = configuration["SERVICE_VERSION"] ?? "";
    return Results.Text(version);
}).AllowAnonymous();

app.MapGet("/versions", async (
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    CancellationToken cancellationToken) =>
{
    HttpClient httpClient = httpClientFactory.CreateClient(VersionReport.HttpClientName);
    VersionReport report = await VersionReport.CollectAsync(httpClient, configuration, cancellationToken);
    return Results.Ok(report);
}).AllowAnonymous().Produces<VersionReport>(StatusCodes.Status200OK, "application/json");

app.MapReverseProxy().AllowAnonymous();

app.Run();

public partial class Program
{
}