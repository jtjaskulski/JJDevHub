using System.Net;
using System.Net.Http.Headers;

using Cv.Application.ReadModels;

using JJDevHub.Auth;
using JJDevHub.EventStore;
using JJDevHub.Testing;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

namespace Cv.Api.Tests
{
    public sealed class PublicCvHostTests
    {
        [Fact]
        public async Task Public_host_starts_without_event_store_or_http_client()
        {
            await using PublicCvHost factory = new();

            using HttpResponseMessage response = await factory.GetAsync("/", null);

            factory.Services.GetService<IEventStore>().ShouldBeNull();
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            string root = Root();
            string api = Path.Combine(root, "src", "services", "Cv", "Cv.Api");
            foreach (string file in Directory.EnumerateFiles(api, "*.cs", SearchOption.AllDirectories))
            {
                string text = File.ReadAllText(file);
                text.ShouldNotContain("AddHttpClient");
                text.ShouldNotContain("new HttpClient");
            }
        }

        [Fact]
        public async Task Manage_without_token_is_unauthorized()
        {
            await using PublicCvHost factory = new();

            using HttpResponseMessage response = await factory.GetAsync("/manage", null);

            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Manage_as_student_is_forbidden()
        {
            await using PublicCvHost factory = new();

            using HttpResponseMessage response = await factory.GetAsync("/manage", AuthRules.Student);

            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task Student_reads_public_page()
        {
            await using PublicCvHost factory = new();

            using HttpResponseMessage response = await factory.GetAsync("/", AuthRules.Student);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            response.Headers.ETag.ShouldBeNull();
        }

        [Fact]
        public void Read_path_does_not_open_the_event_store()
        {
            string root = Root();
            string endpoints = File.ReadAllText(Path.Combine(root, "src", "services", "Cv", "Cv.Api", "Endpoints", "CvEndpoints.cs"));
            string queries = File.ReadAllText(Path.Combine(root, "src", "services", "Cv", "Cv.Infrastructure", "Read", "DapperCvQueries.cs"));
            string program = File.ReadAllText(Path.Combine(root, "src", "services", "Cv", "Cv.Api", "Program.cs"));

            endpoints.ShouldNotContain("IEventStore");
            endpoints.ShouldNotContain("ETag");
            queries.ShouldNotContain("IEventStore");
            queries.ShouldNotContain("stream_events");
            queries.ShouldNotContain("HttpClient");
            queries.ShouldNotContain("MarkdownHtml");
            queries.ShouldNotContain("learning_read");
            queries.ShouldContain("LEFT JOIN technology_copy");
            queries.ShouldNotContain("INNER JOIN");
            queries.ShouldContain("hidden = false");
            program.ShouldNotContain("AddHttpClient");
        }

        private static string Root()
        {
            DirectoryInfo? directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null)
            {
                if (File.Exists(Path.Combine(directory.FullName, "JJDevHub.slnx")))
                {
                    return directory.FullName;
                }

                directory = directory.Parent;
            }

            throw new InvalidOperationException("Brak korzenia repozytorium.");
        }
    }

    internal sealed class PublicCvHost : WebApplicationFactory<Program>
    {
        public MemoryCvQueries Queries { get; } = new();

        public async Task<HttpResponseMessage> GetAsync(string path, string? role)
        {
            HttpClient client = CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            if (role is not null)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", JwksStub.Shared.Issue(role, role));
            }

            return await client.SendAsync(request, TestContext.Current.CancellationToken);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("Cv:Memory", "true");
            builder.UseSetting("ConnectionStrings:cv-write", "");
            builder.UseSetting("ConnectionStrings:cv-read", "");
            builder.UseSetting("Auth:Authority", JwksStub.Shared.Authority);
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<ICvQueries>(Queries);
            });
        }
    }

    internal sealed class MemoryCvQueries : ICvQueries
    {
        public Task<PublicCv> ReadPublicAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(new PublicCv(null, [], [], [], [], [], []));
        }

        public Task<ManagedCv> ReadManagedAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(new ManagedCv(null, [], [], [], [], [], []));
        }
    }
}