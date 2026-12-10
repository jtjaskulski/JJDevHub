using Identity.Api;
using Identity.Application.UseCases.Handlers;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Shouldly;

namespace Identity.Api.Tests
{
    public sealed class SeedOwnerCommandLineTests
    {
        [Fact]
        public async Task Missing_credentials_returns_one_and_does_not_call_handler()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var logger = new CaptureLogger();
            var services = new ServiceCollection();
            services.AddScoped<SeedOwnerHandler>(_ => throw new InvalidOperationException("handler"));
            await using ServiceProvider provider = services.BuildServiceProvider();

            int code = await SeedOwnerCommandLine.RunAsync(new MissingOwnerEnvironment(), provider, logger, cancellationToken);

            code.ShouldBe(1);
            logger.Lines.ShouldContain("Brak OWNER_EMAIL albo OWNER_PASSWORD.");
        }

        private sealed class MissingOwnerEnvironment : IOwnerEnvironment
        {
            public OwnerCredential? Read()
            {
                return null;
            }
        }

        private sealed class CaptureLogger : ILogger
        {
            public List<string> Lines { get; } = [];

            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull
            {
                return null;
            }

            public bool IsEnabled(LogLevel logLevel)
            {
                return true;
            }

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                Lines.Add(formatter(state, exception));
            }
        }
    }
}