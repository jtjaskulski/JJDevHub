using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;

using Contact.Api.Stream;

using JJDevHub.Auth;
using JJDevHub.Testing;

using Microsoft.Extensions.Logging;

using Shouldly;

namespace Contact.Api.Tests
{
    public sealed class InboxAuthTests
    {
        [Fact]
        public async Task Student_cannot_read_recruiter_inbox()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Get("/inquiries/recruiters", AuthRules.Student), cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task Student_cannot_read_student_inbox()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Get("/inquiries/students", AuthRules.Student), cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task Student_cannot_open_stream()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(Get("/inquiries/stream", AuthRules.Student), cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task Guest_inbox_returns_401()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage students = await client.GetAsync("/inquiries/students", cancellationToken);
            using HttpResponseMessage recruiters = await client.GetAsync("/inquiries/recruiters", cancellationToken);

            students.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            recruiters.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Guest_stream_returns_401()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.GetAsync("/inquiries/stream", cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task List_rejects_access_token_query()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();
            string token = JwksStub.Shared.Issue(AuthRules.Owner, "owner-1");

            using HttpResponseMessage response = await client.GetAsync("/inquiries/students?access_token=" + Uri.EscapeDataString(token), cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Stream_accepts_access_token_query()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(10);
            string token = JwksStub.Shared.Issue(AuthRules.Owner, "owner-1");
            using var request = new HttpRequestMessage(HttpMethod.Get, "/inquiries/stream?access_token=" + Uri.EscapeDataString(token));

            using HttpResponseMessage response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            response.Content.Headers.ContentType?.MediaType.ShouldBe("text/event-stream");
        }

        [Fact]
        public async Task Stream_content_type_is_event_stream()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new ContactApiFactory();
            using HttpClient client = factory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(10);

            using HttpResponseMessage response = await client.SendAsync(
                Get("/inquiries/stream", AuthRules.Owner),
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            response.Content.Headers.ContentType?.MediaType.ShouldBe("text/event-stream");
        }

        [Fact]
        public async Task Stream_access_log_omits_query()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var lines = new ConcurrentQueue<string>();
            var tags = new List<string>();
            using var listener = new ActivityListener
            {
                ShouldListenTo = static _ => true,
                Sample = static (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
                ActivityStopped = activity =>
                {
                    foreach (KeyValuePair<string, object?> tag in activity.TagObjects)
                    {
                        tags.Add(tag.Key + "=" + tag.Value);
                    }
                },
            };
            ActivitySource.AddActivityListener(listener);
            string token = JwksStub.Shared.Issue(AuthRules.Owner, "owner-log");
            await using var factory = new ContactApiFactory(new LineLog(lines));
            using HttpClient client = factory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(10);
            using var request = new HttpRequestMessage(HttpMethod.Get, "/inquiries/stream?access_token=" + Uri.EscapeDataString(token));
            using HttpResponseMessage response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            response.Dispose();
            bool sawPath = await WaitForPathAsync(lines, "/inquiries/stream", cancellationToken);

            sawPath.ShouldBeTrue();
            foreach (string line in lines)
            {
                line.Contains(token, StringComparison.Ordinal).ShouldBeFalse();
            }

            foreach (string tag in tags)
            {
                tag.Contains(token, StringComparison.Ordinal).ShouldBeFalse();
            }
        }

        private static HttpRequestMessage Get(string path, string role)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", JwksStub.Shared.Issue(role, "actor-1"));
            return request;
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
    }
}
