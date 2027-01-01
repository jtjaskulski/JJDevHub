using System.Text.Json;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Shouldly;

namespace JJDevHub.Gateway.Tests
{
    public sealed class AuthorityPortTests
    {
        [Fact]
        public async Task Gateway_authority_uses_identity_container_port()
        {
            await using var factory = new WebApplicationFactory<Program>();
            IHostEnvironment environment = factory.Services.GetRequiredService<IHostEnvironment>();
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            string text = await File.ReadAllTextAsync(
                Path.Combine(environment.ContentRootPath, "appsettings.json"),
                cancellationToken);
            using JsonDocument document = JsonDocument.Parse(text);
            string? authority = document.RootElement.GetProperty("Auth").GetProperty("Authority").GetString();

            authority.ShouldBe("http://identity:8080");
        }

        [Fact]
        public async Task Compose_authority_uses_identity_container_port()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            string root = RepoRoot();
            string appHost = await File.ReadAllTextAsync(
                Path.Combine(root, "src", "apphost", "JJDevHub.AppHost", "AppHost.cs"),
                cancellationToken);
            string learning = await File.ReadAllTextAsync(
                Path.Combine(root, "src", "services", "Learning", "Learning.Api", "appsettings.json"),
                cancellationToken);
            string identity = await File.ReadAllTextAsync(
                Path.Combine(root, "src", "services", "Identity", "Identity.Api", "appsettings.json"),
                cancellationToken);

            appHost.ShouldContain("Auth__Authority\"] = \"http://\" + identityName + \":8080\"");
            appHost.ShouldNotContain("Auth__Authority\"] = \"http://\" + identityName;");
            learning.ShouldContain("http://identity:8080");
            identity.ShouldContain("http://identity:8080");
        }

        private static string RepoRoot()
        {
            string? directory = AppContext.BaseDirectory;
            while (!string.IsNullOrEmpty(directory))
            {
                if (File.Exists(Path.Combine(directory, "src", "apphost", "JJDevHub.AppHost", "AppHost.cs")))
                {
                    return directory;
                }

                directory = Directory.GetParent(directory)?.FullName;
            }

            throw new InvalidOperationException("Brak korzenia repozytorium.");
        }
    }
}
