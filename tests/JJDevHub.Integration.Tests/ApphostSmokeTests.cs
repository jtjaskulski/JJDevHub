using System.Net;

using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;
using Aspire.Hosting.Testing;

using Shouldly;

namespace JJDevHub.Integration.Tests
{
    [Collection(nameof(IntegrationCollection))]
    public sealed class ApphostSmokeTests
    {
        private static readonly TimeSpan StartupLimit = TimeSpan.FromMinutes(4);

        [Fact]
        [Trait("Category", "Integration")]
        public async Task Apphost_starts_gateway_and_learning()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            IDistributedApplicationTestingBuilder builder = await DistributedApplicationTestingBuilder
                .CreateAsync<Projects.JJDevHub_AppHost>(
                    ["Parameters:service-version=0.0.0-test"],
                    cancellationToken);
            DropLaptopVolume(Required(builder, "postgres"));
            DotnetProjectResource identity = RequiredProject(builder, "identity");
            builder.CreateResourceBuilder(identity)
                .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
                .WithEnvironment("Identity__EphemeralKeys", "true");
            await using DistributedApplication app = await builder.BuildAsync(cancellationToken);
            await app.StartAsync(cancellationToken);
            using HttpClient gateway = app.CreateHttpClient("gateway", "http");
            using HttpClient learning = app.CreateHttpClient("learning", "http");
            gateway.Timeout = TimeSpan.FromSeconds(5);
            learning.Timeout = TimeSpan.FromSeconds(5);

            HttpStatusCode gatewayStatus = await WaitForLiveAsync(gateway, "brama nie wstała", cancellationToken);
            HttpStatusCode learningStatus = await WaitForLiveAsync(learning, "learning nie wstał", cancellationToken);

            gatewayStatus.ShouldBe(HttpStatusCode.OK);
            learningStatus.ShouldBe(HttpStatusCode.OK);
        }

        private static void DropLaptopVolume(IResource postgres)
        {
            ContainerMountAnnotation? named = null;
            foreach (IResourceAnnotation annotation in postgres.Annotations)
            {
                if (annotation is ContainerMountAnnotation mount && mount.Source == "jjdevhub-postgres")
                {
                    named = mount;
                    break;
                }
            }

            if (named is null)
            {
                throw new InvalidOperationException("Brak wolumenu jjdevhub-postgres.");
            }

            postgres.Annotations.Remove(named);
        }

        private static DotnetProjectResource RequiredProject(IDistributedApplicationTestingBuilder builder, string name)
        {
            if (Required(builder, name) is DotnetProjectResource project)
            {
                return project;
            }

            throw new InvalidOperationException("Zasób " + name + " nie jest projektem.");
        }

        private static IResource Required(IDistributedApplicationTestingBuilder builder, string name)
        {
            foreach (IResource resource in builder.Resources)
            {
                if (resource.Name == name)
                {
                    return resource;
                }
            }

            throw new InvalidOperationException("Brak zasobu " + name + ".");
        }

        private static async Task<HttpStatusCode> WaitForLiveAsync(
            HttpClient client,
            string failure,
            CancellationToken cancellationToken)
        {
            DateTimeOffset deadline = TimeProvider.System.GetUtcNow().Add(StartupLimit);
            while (TimeProvider.System.GetUtcNow() < deadline)
            {
                cancellationToken.ThrowIfCancellationRequested();
                HttpStatusCode? status = await ReadLiveAsync(client, cancellationToken);
                if (status == HttpStatusCode.OK)
                {
                    return status.Value;
                }

                await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken);
            }

            throw new InvalidOperationException(failure);
        }

        private static async Task<HttpStatusCode?> ReadLiveAsync(HttpClient client, CancellationToken cancellationToken)
        {
            try
            {
                using HttpResponseMessage response = await client.GetAsync("/health/live", cancellationToken);
                return response.StatusCode;
            }
            catch (HttpRequestException)
            {
                return null;
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return null;
            }
        }
    }
}