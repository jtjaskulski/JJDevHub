using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Text;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Shouldly;

using Yarp.ReverseProxy.Configuration;

namespace JJDevHub.Gateway.Tests
{
    public sealed class ContactRouteTests
    {
        [Fact]
        public void Contact_route_removes_prefix_and_is_outside_catalog_writes()
        {
            using var factory = new WebApplicationFactory<Program>();
            string[]? prefixes = factory.Services.GetRequiredService<IConfiguration>().GetSection("Auth:WritePrefixes").Get<string[]>();
            IProxyConfig config = factory.Services.GetRequiredService<IProxyConfigProvider>().GetConfig();
            RouteConfig? contact = null;
            foreach (RouteConfig route in config.Routes)
            {
                if (route.RouteId == "contact")
                {
                    contact = route;
                }
            }

            prefixes.ShouldNotBeNull();
            prefixes.ShouldNotContain("/contact");
            contact.ShouldNotBeNull();
            bool found = false;
            if (contact.Transforms is not null)
            {
                foreach (IReadOnlyDictionary<string, string> transform in contact.Transforms)
                {
                    if (transform.TryGetValue("PathRemovePrefix", out string? prefix) && prefix == "/contact")
                    {
                        found = true;
                    }
                }
            }

            found.ShouldBeTrue();
        }

        [Fact]
        public async Task Anonymous_recruiter_post_reaches_the_origin_without_the_prefix()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var origin = CountingOrigin.Start();
            await using var factory = new HardeningGatewayFactory(origin.Address, 30, contactOrigin: origin.Address);
            using HttpClient client = factory.CreateClient();
            var request = new HttpRequestMessage(HttpMethod.Post, "/contact/inquiries/recruiter")
            {
                Content = new StringContent("{}", Encoding.UTF8, "application/json"),
            };

            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            origin.Count.ShouldBe(1);
            origin.LastPath.ShouldBe("/inquiries/recruiter");
        }

        [Fact]
        public async Task Thirty_first_recruiter_post_returns_429()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var origin = CountingOrigin.Start();
            await using var factory = new HardeningGatewayFactory(origin.Address, 30, contactOrigin: origin.Address);
            using HttpClient client = factory.CreateClient();

            for (int sent = 0; sent < 30; sent++)
            {
                using HttpRequestMessage request = Recruiter();
                using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
                response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            }

            using HttpRequestMessage limitedRequest = Recruiter();
            using HttpResponseMessage limited = await client.SendAsync(limitedRequest, cancellationToken);

            limited.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
            limited.Headers.Contains("Retry-After").ShouldBeTrue();
            origin.Count.ShouldBe(30);
        }

        [Fact]
        public async Task Thirty_first_student_post_is_outside_the_auth_limit()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var origin = CountingOrigin.Start();
            await using var factory = new HardeningGatewayFactory(origin.Address, 30, contactOrigin: origin.Address);
            using HttpClient client = factory.CreateClient();

            for (int sent = 0; sent < 31; sent++)
            {
                using HttpRequestMessage request = new(HttpMethod.Post, "/contact/inquiries/student")
                {
                    Content = new StringContent("{}", Encoding.UTF8, "application/json"),
                };
                using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
                response.StatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
            }

            origin.Count.ShouldBe(31);
        }

        [Fact]
        public void Contact_cluster_does_not_buffer_responses()
        {
            using var factory = new WebApplicationFactory<Program>();
            IProxyConfig config = factory.Services.GetRequiredService<IProxyConfigProvider>().GetConfig();
            ClusterConfig? contact = null;
            foreach (ClusterConfig cluster in config.Clusters)
            {
                if (cluster.ClusterId == "contact")
                {
                    contact = cluster;
                }
            }

            contact.ShouldNotBeNull();
            contact.HttpRequest.ShouldNotBeNull();
            contact.HttpRequest.AllowResponseBuffering.ShouldBe(false);
        }

        [Fact]
        public async Task First_event_arrives_before_the_stream_ends()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var origin = StreamingOrigin.Start();
            await using var factory = new HardeningGatewayFactory(origin.Address, contactOrigin: origin.Address);
            using HttpClient client = factory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(10);
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(limit.Token, cancellationToken);
            using var request = new HttpRequestMessage(HttpMethod.Get, "/contact/inquiries/stream");

            using HttpResponseMessage response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, linked.Token);
            await using System.IO.Stream body = await response.Content.ReadAsStreamAsync(linked.Token);
            string text = await ReadUntilAsync(body, "recruiter", linked.Token);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            text.ShouldContain("kind");
            origin.Completed.ShouldBeFalse();
        }

        [Fact]
        public async Task Stream_access_log_omits_query()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            const string Token = "gateway-stream-token";
            using var origin = StreamingOrigin.Start();
            var lines = new ConcurrentQueue<string>();
            var tags = new ConcurrentQueue<string>();
            using var listener = new ActivityListener
            {
                ShouldListenTo = static _ => true,
                Sample = static (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
                ActivityStopped = activity =>
                {
                    foreach (KeyValuePair<string, object?> tag in activity.TagObjects)
                    {
                        tags.Enqueue(tag.Key + "=" + tag.Value);
                    }
                },
            };
            ActivitySource.AddActivityListener(listener);
            await using HardeningGatewayFactory gateway = new(origin.Address, contactOrigin: origin.Address);
            await using WebApplicationFactory<Program> factory = gateway.WithWebHostBuilder(builder =>
            {
                builder.ConfigureLogging(logging => logging.AddProvider(new LineLog(lines)));
            });
            using HttpClient client = factory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(10);
            using var request = new HttpRequestMessage(HttpMethod.Get, "/contact/inquiries/stream?access_token=" + Token);
            using HttpResponseMessage response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            response.Dispose();
            bool sawPath = await WaitForPathAsync(lines, "/contact/inquiries/stream", cancellationToken);

            sawPath.ShouldBeTrue();
            foreach (string line in lines)
            {
                line.Contains(Token, StringComparison.Ordinal).ShouldBeFalse();
            }

            foreach (string tag in tags.ToArray())
            {
                tag.Contains(Token, StringComparison.Ordinal).ShouldBeFalse();
            }
        }

        private static async Task<string> ReadUntilAsync(System.IO.Stream stream, string marker, CancellationToken cancellationToken)
        {
            var buffer = new byte[256];
            var text = new StringBuilder();
            while (!text.ToString().Contains(marker, StringComparison.Ordinal))
            {
                int read = await stream.ReadAsync(buffer, cancellationToken);
                if (read == 0)
                {
                    break;
                }

                text.Append(Encoding.UTF8.GetString(buffer, 0, read));
            }

            return text.ToString();
        }

        private static async Task<bool> WaitForPathAsync(ConcurrentQueue<string> lines, string path, CancellationToken cancellationToken)
        {
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(limit.Token, cancellationToken);
            while (!linked.IsCancellationRequested)
            {
                foreach (string line in lines)
                {
                    if (line.Contains(path, StringComparison.Ordinal))
                    {
                        return true;
                    }
                }

                try
                {
                    await Task.Delay(20, linked.Token);
                }
                catch (OperationCanceledException) when (limit.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
                {
                    return false;
                }
            }

            return false;
        }

        private sealed class LineLog(ConcurrentQueue<string> lines) : ILoggerProvider, ILogger
        {
            public ILogger CreateLogger(string categoryName)
            {
                return this;
            }

            public void Dispose()
            {
            }

            public IDisposable BeginScope<TState>(TState state)
                where TState : notnull
            {
                return Empty.Instance;
            }

            public bool IsEnabled(LogLevel logLevel)
            {
                return true;
            }

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                lines.Enqueue(formatter(state, exception));
            }

            private sealed class Empty : IDisposable
            {
                public static readonly Empty Instance = new();

                public void Dispose()
                {
                }
            }
        }

        private static HttpRequestMessage Recruiter()
        {
            return new HttpRequestMessage(HttpMethod.Post, "/contact/inquiries/recruiter")
            {
                Content = new StringContent("{}", Encoding.UTF8, "application/json"),
            };
        }
    }
}