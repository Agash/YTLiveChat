using Microsoft.Extensions.Logging;

namespace YTLiveChat.Tests.TestData;

/// <summary>Writes the client's log to the output of the test.</summary>
internal sealed class TestContextLogger(TestContext context) : ILogger<YTLiveChatClient>
{
    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter
    ) => context.WriteLine($"{logLevel}: {formatter(state, exception)} {exception?.Message}");
}
