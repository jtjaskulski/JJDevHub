using Contact.Api;
using Contact.Api.Auth;
using Contact.Api.Endpoints;
using Contact.Application;
using Contact.Application.Ports;
using Contact.Infrastructure;
using Contact.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
bool memory = builder.Configuration.GetValue("Contact:Memory", false);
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

if (memory)
{
    builder.Services.AddContactMemory();
}
else
{
    string writeConnection = Required(builder.Configuration.GetConnectionString("contact-write"), "contact-write");
    Required(builder.Configuration.GetConnectionString("contact-read"), "contact-read");
    builder.Services.AddContactPersistence(writeConnection);
}

WebApplication app = builder.Build();
if (!memory)
{
    await using AsyncServiceScope scope = app.Services.CreateAsyncScope();
    ContactDbContext context = scope.ServiceProvider.GetRequiredService<ContactDbContext>();
    await context.Database.MigrateAsync();
}

app.UseExceptionHandler();
app.MapDefaultEndpoints();
ContactAuth.Use(app);
InquiryEndpoints.Map(app);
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