using Microsoft.Extensions.Logging;

namespace Identity.Infrastructure.Tests
{
    internal sealed class CaptureLoggerProvider : ILoggerProvider
    {
        private readonly CaptureLogger _logger = new();

        public ILogger CreateLogger(string categoryName)
        {
            return _logger;
        }

        public void Dispose()
        {
        }

        public string Text()
        {
            return _logger.Text();
        }

        private sealed class CaptureLogger : ILogger
        {
            private readonly Lock _gate = new();

            private readonly List<string> _lines = [];

            public IDisposable BeginScope<TState>(TState state)
                where TState : notnull
            {
                return Empty.Instance;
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
                string line = formatter(state, exception);
                lock (_gate)
                {
                    _lines.Add(line);
                }
            }

            public string Text()
            {
                lock (_gate)
                {
                    return string.Join('\n', _lines);
                }
            }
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