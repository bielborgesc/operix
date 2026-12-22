using Microsoft.Extensions.Logging;

namespace Operix.Tests.Integration;

/// <summary>Shows the API's errors in the test output, so a 500 in a test can be diagnosed.</summary>
public sealed class TestProgressLoggerProvider : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new ProgressLogger(categoryName);

    public void Dispose() { }

    private sealed class ProgressLogger(string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Error;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
                return;
            TestContext.Progress.WriteLine($"[{logLevel}] {category}: {formatter(state, exception)} {exception}");
        }
    }
}
