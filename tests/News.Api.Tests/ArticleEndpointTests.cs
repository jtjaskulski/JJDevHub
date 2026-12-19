using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

using JJDevHub.Audit;
using JJDevHub.Auth;
using JJDevHub.EventStore;
using JJDevHub.Testing;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using News.Application;
using News.Application.Ports;
using News.Tests;

using Shouldly;

namespace News.Api.Tests
{
    public sealed class ArticleEndpointTests
    {
        [Fact]
        public async Task Post_without_token_is_unauthorized()
        {
            await using NewsApiFactory factory = new();
            using HttpResponseMessage response = await factory.SendAsync(false, "no-token", null);

            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Post_as_owner_returns_created_and_etag()
        {
            await using NewsApiFactory factory = new();
            using HttpResponseMessage response = await factory.SendAsync(true, "create-1", null);

            response.StatusCode.ShouldBe(HttpStatusCode.Created);
            response.Headers.ETag.ShouldNotBeNull();
            response.Headers.ETag.Tag.ShouldBe("\"v1\"");
        }

        [Fact]
        public async Task Put_without_if_match_is_428_and_does_not_call_handler()
        {
            await using NewsApiFactory factory = new();
            using HttpResponseMessage response = await factory.ReviseAsync(null);

            response.StatusCode.ShouldBe(HttpStatusCode.PreconditionRequired);
            factory.Store.Reads.ShouldBe(0);
        }

        [Fact]
        public async Task Put_with_unparsed_if_match_is_412()
        {
            await using NewsApiFactory factory = new();
            using HttpResponseMessage response = await factory.ReviseAsync("W/\"v1\"");

            response.StatusCode.ShouldBe(HttpStatusCode.PreconditionFailed);
            factory.Store.Reads.ShouldBe(0);
        }

        [Fact]
        public async Task Put_with_stale_etag_is_409()
        {
            await using NewsApiFactory factory = new();
            using HttpResponseMessage created = await factory.SendAsync(true, "stale-1", null);
            created.StatusCode.ShouldBe(HttpStatusCode.Created);

            using HttpResponseMessage response = await factory.ReviseAsync("\"v2\"");
            string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            body.ShouldContain("stream.version.conflict");
        }

        [Fact]
        public async Task Post_without_idempotency_key_is_400()
        {
            await using NewsApiFactory factory = new();
            using HttpResponseMessage response = await factory.SendAsync(true, null, null);

            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldContain("news.idempotency.required");
        }

        [Fact]
        public async Task Repeated_post_replays_the_same_etag()
        {
            await using NewsApiFactory factory = new();
            using HttpResponseMessage first = await factory.SendAsync(true, "same-key", null);
            using HttpResponseMessage second = await factory.SendAsync(true, "same-key", null);

            first.StatusCode.ShouldBe(HttpStatusCode.Created);
            second.Headers.ETag.ShouldNotBeNull();
            first.Headers.ETag.ShouldNotBeNull();
            second.Headers.ETag.Tag.ShouldBe(first.Headers.ETag.Tag);
        }

        [Fact]
        public async Task Put_without_token_is_unauthorized()
        {
            await using NewsApiFactory factory = new();
            HttpClient client = factory.CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Put, "/articles/notatka");
            request.Content = JsonContent.Create(new
            {
                titlePl = "Inny",
                titleEn = "Other",
                bodyPl = "# Tresc",
                bodyEn = "# Body",
                visibility = "students",
            });

            using HttpResponseMessage response = await client.SendAsync(request, TestContext.Current.CancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            factory.Store.Reads.ShouldBe(0);
        }

        [Fact]
        public async Task Article_get_is_anonymous_and_writes_require_owner()
        {
            await using NewsApiFactory factory = new();
            EndpointDataSource source = factory.Services.GetRequiredService<EndpointDataSource>();
            int gets = 0;
            int writes = 0;
            foreach (Endpoint endpoint in source.Endpoints)
            {
                if (endpoint is not RouteEndpoint route || route.RoutePattern.RawText is not string raw)
                {
                    continue;
                }

                if (!raw.Contains("articles", StringComparison.Ordinal))
                {
                    continue;
                }

                HttpMethodMetadata? methods = endpoint.Metadata.GetMetadata<HttpMethodMetadata>();
                methods.ShouldNotBeNull();
                if (methods.HttpMethods.Contains("GET"))
                {
                    gets++;
                    endpoint.Metadata.GetMetadata<IAllowAnonymous>().ShouldNotBeNull();
                    endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().ShouldBeEmpty();
                    continue;
                }

                writes++;
                IAuthorizeData? authorize = endpoint.Metadata.GetMetadata<IAuthorizeData>();
                authorize.ShouldNotBeNull();
                authorize.Policy.ShouldBe(AuthRules.Owner);
            }

            gets.ShouldBe(2);
            writes.ShouldBe(3);
        }

        [Fact]
        public void Read_queries_do_not_open_the_write_database()
        {
            string root = Root();
            string projector = File.ReadAllText(Path.Combine(root, "src", "services", "News", "News.Projector", "Program.cs"));
            projector.ShouldNotContain("news-write");

            string endpoints = File.ReadAllText(Path.Combine(root, "src", "services", "News", "News.Api", "Endpoints", "ArticleEndpoints.cs"));
            endpoints.ShouldNotContain("IEventStore");

            string queries = File.ReadAllText(Path.Combine(root, "src", "services", "News", "News.Infrastructure", "Read", "DapperArticleQueries.cs"));
            queries.ShouldContain("ANY(@visibilities)");
            queries.ShouldContain("article_document");
            queries.ShouldNotContain("IEventStore");
            queries.ShouldNotContain("stream_events");
            queries.ShouldNotContain("news_write");
            queries.ShouldNotContain("learning_read");
            int list = queries.IndexOf("private const string ListSql", StringComparison.Ordinal);
            int detail = queries.IndexOf("private const string DetailSql", StringComparison.Ordinal);
            list.ShouldBeGreaterThanOrEqualTo(0);
            detail.ShouldBeGreaterThan(list);
            string listSql = queries[list..detail];
            listSql.ShouldNotContain("bodyPl");
            listSql.ShouldNotContain("bodyEn");

            string[] handlers = ["CreateArticleHandler.cs", "ReviseArticleHandler.cs", "PublishArticleHandler.cs"];
            foreach (string handler in handlers)
            {
                string source = File.ReadAllText(Path.Combine(
                    root,
                    "src",
                    "services",
                    "News",
                    "News.Application",
                    "UseCases",
                    "Handlers",
                    handler));
                source.ShouldNotContain("article_document");
                source.ShouldNotContain("news-read");
            }
        }

        private static string Root()
        {
            DirectoryInfo? dir = new(AppContext.BaseDirectory);
            while (dir is not null)
            {
                if (File.Exists(Path.Combine(dir.FullName, "JJDevHub.slnx")))
                {
                    return dir.FullName;
                }

                dir = dir.Parent;
            }

            throw new InvalidOperationException("Brak korzenia repozytorium.");
        }
    }

    internal sealed class NewsApiFactory : WebApplicationFactory<Program>
    {
        public MemoryArticleStore Store { get; } = new();

        public async Task<HttpResponseMessage> SendAsync(bool owner, string? key, string? etag)
        {
            HttpClient client = CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Post, "/articles");
            if (owner)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", JwksStub.Shared.Issue(AuthRules.Owner, "owner"));
            }

            if (key is not null)
            {
                request.Headers.TryAddWithoutValidation("Idempotency-Key", key);
            }

            if (etag is not null)
            {
                request.Headers.TryAddWithoutValidation("If-Match", etag);
            }

            request.Content = JsonContent.Create(new
            {
                slug = "notatka",
                titlePl = "Tytuł",
                titleEn = "Title",
                bodyPl = "# Tresc",
                bodyEn = "# Body",
                visibility = "public",
            });
            return await client.SendAsync(request);
        }

        public async Task<HttpResponseMessage> ReviseAsync(string? etag)
        {
            HttpClient client = CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Put, "/articles/notatka");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", JwksStub.Shared.Issue(AuthRules.Owner, "owner"));
            if (etag is not null)
            {
                request.Headers.TryAddWithoutValidation("If-Match", etag);
            }

            request.Content = JsonContent.Create(new
            {
                titlePl = "Inny",
                titleEn = "Other",
                bodyPl = "# Tresc",
                bodyEn = "# Body",
                visibility = "students",
            });
            return await client.SendAsync(request);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("News:Memory", "true");
            builder.UseSetting("ConnectionStrings:news-write", "");
            builder.UseSetting("ConnectionStrings:news-read", "");
            builder.UseSetting("Auth:Authority", JwksStub.Shared.Authority);
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton(Store);
                services.AddSingleton<IEventStore>(Store);
                services.AddSingleton<IArticleIndex>(Store);
                services.AddSingleton<IOutbox>(Store);
                services.AddSingleton<IUnitOfWork>(Store);
                services.AddSingleton<IAuditLog>(Store);
                services.AddSingleton<IIdempotencyStore, MemoryIdempotency>();
            });
        }

        private sealed class MemoryIdempotency : IIdempotencyStore
        {
            private readonly Dictionary<string, IdempotencyEntry> _rows = [];

            public Task<IIdempotencyLock> AcquireAsync(string scope, string key, CancellationToken cancellationToken)
            {
                _rows.TryGetValue(scope + "\n" + key, out IdempotencyEntry? existing);
                return Task.FromResult<IIdempotencyLock>(new Lock(_rows, scope, key, existing));
            }

            private sealed class Lock : IIdempotencyLock
            {
                private readonly Dictionary<string, IdempotencyEntry> _rows;
                private readonly string _id;

                public Lock(Dictionary<string, IdempotencyEntry> rows, string scope, string key, IdempotencyEntry? existing)
                {
                    _rows = rows;
                    _id = scope + "\n" + key;
                    Existing = existing;
                }

                public IdempotencyEntry? Existing { get; }

                public Task SaveAsync(IdempotencyEntry entry, CancellationToken cancellationToken)
                {
                    _rows[_id] = entry;
                    return Task.CompletedTask;
                }

                public Task CompleteAsync(CancellationToken cancellationToken)
                {
                    return Task.CompletedTask;
                }

                public ValueTask DisposeAsync()
                {
                    return ValueTask.CompletedTask;
                }
            }
        }
    }
}