using System.Net;

using Learning.Infrastructure.Health;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

using Shouldly;

namespace Learning.Api.Tests
{
    public sealed class HealthProbeTests
    {
        [Fact]
        public async Task Live_stays_ok_when_database_check_fails()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using FailedHost host = FailedHost.Start();
            using HttpClient client = host.CreateClient();

            HttpResponseMessage live = await client.GetAsync("/health/live", cancellationToken);
            HttpResponseMessage ready = await client.GetAsync("/health/ready", cancellationToken);

            live.StatusCode.ShouldBe(HttpStatusCode.OK);
            ready.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        }

        [Fact]
        public async Task Ready_body_omits_password()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using FailedHost host = FailedHost.Start();
            using HttpClient client = host.CreateClient();

            HttpResponseMessage ready = await client.GetAsync("/health/ready", cancellationToken);
            string body = await ready.Content.ReadAsStringAsync(cancellationToken);

            ready.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
            body.ShouldBe("Unhealthy");
            body.ShouldNotContain("Password=");
            body.ShouldNotContain("Host=");
        }

        [Fact]
        public void Api_checks_write_without_kafka_or_live_tag()
        {
            using var factory = new LearningApiFactory();
            HealthCheckServiceOptions options = factory.Services.GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value;

            string[] names = options.Registrations
                .Select(registration => registration.Name)
                .Order(StringComparer.Ordinal)
                .ToArray();
            names.ShouldContain(LearningHealthChecks.SelfName);
            names.ShouldContain(LearningHealthChecks.WriteName);
            names.ShouldNotContain(LearningHealthChecks.KafkaName);
            names.ShouldNotContain(LearningHealthChecks.ReadName);
            HealthCheckRegistration self = One(options, LearningHealthChecks.SelfName);
            self.Tags.ShouldContain(LearningHealthChecks.LiveTag);
            HealthCheckRegistration write = One(options, LearningHealthChecks.WriteName);
            write.Tags.ShouldContain(LearningHealthChecks.ReadyTag);
            write.Tags.ShouldNotContain(LearningHealthChecks.LiveTag);
            write.Timeout.ShouldBe(LearningHealthChecks.CheckTimeout);
        }

        private static HealthCheckRegistration One(HealthCheckServiceOptions options, string name)
        {
            HealthCheckRegistration? found = null;
            foreach (HealthCheckRegistration registration in options.Registrations)
            {
                if (registration.Name == name)
                {
                    found = registration;
                    break;
                }
            }

            if (found is null)
            {
                throw new InvalidOperationException($"Brak checka {name}.");
            }

            return found;
        }

        private static void FailWrite(IServiceCollection services)
        {
            services.PostConfigure<HealthCheckServiceOptions>(options =>
            {
                HealthCheckRegistration? existing = null;
                foreach (HealthCheckRegistration registration in options.Registrations)
                {
                    if (registration.Name == LearningHealthChecks.WriteName)
                    {
                        existing = registration;
                        break;
                    }
                }

                if (existing is null)
                {
                    throw new InvalidOperationException("Brak checka learning-write.");
                }

                options.Registrations.Remove(existing);
                options.Registrations.Add(new HealthCheckRegistration(
                    LearningHealthChecks.WriteName,
                    static _ => new FailingCheck(),
                    failureStatus: null,
                    tags: [LearningHealthChecks.ReadyTag]));
            });
        }

        private sealed class FailedHost : IAsyncDisposable
        {
            private readonly LearningApiFactory _factory;

            private readonly WebApplicationFactory<Program> _host;

            private FailedHost(LearningApiFactory factory, WebApplicationFactory<Program> host)
            {
                _factory = factory;
                _host = host;
            }

            public static FailedHost Start()
            {
                var factory = new LearningApiFactory();
                WebApplicationFactory<Program> host = factory.WithWebHostBuilder(builder =>
                {
                    builder.ConfigureTestServices(FailWrite);
                });
                return new FailedHost(factory, host);
            }

            public HttpClient CreateClient()
            {
                return _host.CreateClient();
            }

            public async ValueTask DisposeAsync()
            {
                await _host.DisposeAsync();
                await _factory.DisposeAsync();
            }
        }

        private sealed class FailingCheck : IHealthCheck
        {
            public Task<HealthCheckResult> CheckHealthAsync(
                HealthCheckContext context,
                CancellationToken cancellationToken = default)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return Task.FromResult(new HealthCheckResult(
                    HealthStatus.Unhealthy,
                    exception: new InvalidOperationException("Password=learning;Host=127.0.0.1")));
            }
        }
    }
}