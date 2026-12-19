using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

using Cv.Application;
using Cv.Application.Ports;
using Cv.Application.Tests;

using JJDevHub.Audit;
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
    public sealed class SectionEndpointTests
    {
        [Fact]
        public async Task Post_without_token_is_unauthorized()
        {
            await using CvApiFactory factory = new();

            using HttpResponseMessage response = await factory.CreateProfileAsync(false, "no-token", AuthRules.Owner);

            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Post_with_rejected_token_is_problem()
        {
            await using CvApiFactory factory = new();
            HttpClient client = factory.CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Post, "/profiles");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-jwt");
            request.Content = JsonContent.Create(new
            {
                headlinePl = "Jakub",
                headlineEn = "Jakub",
            });

            using HttpResponseMessage response = await client.SendAsync(request, TestContext.Current.CancellationToken);
            string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            response.Content.Headers.ContentType.ShouldNotBeNull();
            response.Content.Headers.ContentType.MediaType.ShouldBe("application/problem+json");
            body.ShouldContain("cv.token.invalid");
        }

        [Fact]
        public async Task Post_as_student_is_forbidden()
        {
            await using CvApiFactory factory = new();

            using HttpResponseMessage response = await factory.CreateProfileAsync(true, "student-1", AuthRules.Student);
            string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            body.ShouldContain("cv.owner.required");
        }

        [Fact]
        public async Task Put_without_if_match_is_428_and_does_not_read_the_stream()
        {
            await using CvApiFactory factory = new();

            using HttpResponseMessage response = await factory.ReviseProfileAsync(Guid.CreateVersion7(), null);

            response.StatusCode.ShouldBe(HttpStatusCode.PreconditionRequired);
            factory.Store.Reads.ShouldBe(0);
        }

        [Fact]
        public async Task Put_with_stale_etag_is_409()
        {
            await using CvApiFactory factory = new();
            using HttpResponseMessage created = await factory.CreateProfileAsync(true, "stale-1", AuthRules.Owner);
            Guid id = IdFrom(created);

            using HttpResponseMessage response = await factory.ReviseProfileAsync(id, "\"v2\"");
            string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            body.ShouldContain("stream.version.conflict");
        }

        [Fact]
        public async Task Second_profile_is_conflict()
        {
            await using CvApiFactory factory = new();

            using HttpResponseMessage first = await factory.CreateProfileAsync(true, "profile-1", AuthRules.Owner);
            using HttpResponseMessage second = await factory.CreateProfileAsync(true, "profile-2", AuthRules.Owner);
            string body = await second.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

            first.StatusCode.ShouldBe(HttpStatusCode.Created);
            second.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            body.ShouldContain("cv.profile.exists");
        }

        private static Guid IdFrom(HttpResponseMessage response)
        {
            if (!response.Headers.TryGetValues("Location", out IEnumerable<string>? values) || values is null)
            {
                throw new InvalidOperationException("Brak Location.");
            }

            string path = values.Single();
            string id = path[(path.LastIndexOf('/') + 1)..];
            return Guid.Parse(id);
        }
    }

    internal sealed class CvApiFactory : WebApplicationFactory<Program>
    {
        public MemorySectionStore Store { get; } = new();

        public async Task<HttpResponseMessage> CreateProfileAsync(bool token, string? key, string role)
        {
            HttpClient client = CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Post, "/profiles");
            if (token)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", JwksStub.Shared.Issue(role, role));
            }

            if (key is not null)
            {
                request.Headers.TryAddWithoutValidation("Idempotency-Key", key);
            }

            request.Content = JsonContent.Create(new
            {
                headlinePl = "Jakub",
                headlineEn = "Jakub",
            });
            return await client.SendAsync(request, TestContext.Current.CancellationToken);
        }

        public async Task<HttpResponseMessage> ReviseProfileAsync(Guid id, string? etag)
        {
            HttpClient client = CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Put, "/profiles/" + id.ToString("D"));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", JwksStub.Shared.Issue(AuthRules.Owner, "owner"));
            if (etag is not null)
            {
                request.Headers.TryAddWithoutValidation("If-Match", etag);
            }

            request.Content = JsonContent.Create(new
            {
                headlinePl = "Inny",
                headlineEn = "Other",
            });
            return await client.SendAsync(request, TestContext.Current.CancellationToken);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("Cv:Memory", "true");
            builder.UseSetting("ConnectionStrings:cv-write", "");
            builder.UseSetting("Auth:Authority", JwksStub.Shared.Authority);
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton(Store);
                services.AddSingleton<IEventStore>(Store);
                services.AddSingleton<ISectionIndex>(Store);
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