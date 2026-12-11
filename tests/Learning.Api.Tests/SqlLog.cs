using System.Text;

using Microsoft.Extensions.Logging;

namespace Learning.Api.Tests
{
    public sealed class SqlLog : ILoggerProvider
    {
        private readonly Lock _gate = new();
        private readonly List<string> _lines = [];

        public void Clear()
        {
            lock (_gate)
            {
                _lines.Clear();
            }
        }

        public string Text()
        {
            lock (_gate)
            {
                return string.Join('\n', _lines);
            }
        }

        public ILogger CreateLogger(string categoryName)
        {
            return new LineLogger(this, categoryName);
        }

        public void Dispose()
        {
        }

        private void Add(string line)
        {
            lock (_gate)
            {
                _lines.Add(line);
            }
        }

        private sealed class LineLogger(SqlLog owner, string category) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull
            {
                return null;
            }

            public bool IsEnabled(LogLevel logLevel)
            {
                return category.StartsWith("Npgsql", StringComparison.Ordinal);
            }

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                if (!IsEnabled(logLevel))
                {
                    return;
                }

                var text = new StringBuilder();
                text.Append(formatter(state, exception));
                text.Append(' ');
                text.Append(state);
                owner.Add(text.ToString());
            }
        }
    }
}