using System.Diagnostics;
using System.Net;

using EFCore.NamingConventions;

using Identity.Infrastructure.Persistence;

using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;

using Shouldly;

using Testcontainers.PostgreSql;

namespace Identity.Api.Tests
{
    public sealed class MigrateTests
    {
        [Fact]
        public async Task Production_host_starts_without_migrating()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new IdentityApiFactory("Production")
                .WithWebHostBuilder(builder => builder.UseSetting("SERVICE_VERSION", "identity-v0.1.0"));
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.GetAsync("/version", cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            body.ShouldBe("identity-v0.1.0");
        }

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Migrate_argument_applies_write_schema_and_exits()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using PostgreSqlContainer container = new PostgreSqlBuilder("postgres:18")
                .WithDatabase("identity_write")
                .Build();
            await container.StartAsync(cancellationToken);
            string connectionString = container.GetConnectionString();

            int exitCode = await RunMigrateAsync(connectionString, cancellationToken);
            IReadOnlyList<string> applied = await AppliedMigrationsAsync(connectionString, cancellationToken);

            exitCode.ShouldBe(0);
            applied.ShouldNotBeEmpty();
        }

        private static async Task<int> RunMigrateAsync(string connectionString, CancellationToken cancellationToken)
        {
            string assembly = Path.Combine(AppContext.BaseDirectory, "Identity.Api.dll");
            var start = new ProcessStartInfo
            {
                FileName = "dotnet",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            start.ArgumentList.Add(assembly);
            start.ArgumentList.Add("migrate");
            start.Environment["ASPNETCORE_ENVIRONMENT"] = "Production";
            start.Environment["DOTNET_ENVIRONMENT"] = "Production";
            start.Environment["ConnectionStrings__identity-write"] = connectionString;

            using Process process = Process.Start(start) ?? throw new InvalidOperationException("Nie wystartował proces migracji.");
            Task<string> output = process.StandardOutput.ReadToEndAsync(cancellationToken);
            Task<string> error = process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);
            await output;
            string stderr = await error;
            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException(stderr);
            }

            return process.ExitCode;
        }

        private static async Task<IReadOnlyList<string>> AppliedMigrationsAsync(
            string connectionString,
            CancellationToken cancellationToken)
        {
            var options = new DbContextOptionsBuilder<IdentityDbContext>()
                .UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention()
                .UseOpenIddict()
                .Options;
            await using var context = new IdentityDbContext(options);
            IEnumerable<string> applied = await context.Database.GetAppliedMigrationsAsync(cancellationToken);
            return [.. applied];
        }
    }
}
