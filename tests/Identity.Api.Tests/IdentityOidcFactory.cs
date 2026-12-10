using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Identity.Api.Tests
{
    public sealed class IdentityOidcFactory : WebApplicationFactory<Program>
    {
        private readonly string _connectionString;

        public IdentityOidcFactory(string connectionString)
        {
            _connectionString = connectionString;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting(WebHostDefaults.EnvironmentKey, "Development");
            builder.UseSetting("ConnectionStrings:identity-write", _connectionString);
            builder.UseSetting("Identity:MigrateOnStartup", "true");
            builder.UseSetting("Identity:WritesEnabled", "true");
            builder.UseSetting("Identity:SeedClients", "true");
            builder.UseSetting("Identity:EphemeralKeys", "true");
            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:identity-write"] = _connectionString,
                    ["Identity:MigrateOnStartup"] = "true",
                    ["Identity:WritesEnabled"] = "true",
                    ["Identity:SeedClients"] = "true",
                    ["Identity:EphemeralKeys"] = "true",
                });
            });
        }
    }
}