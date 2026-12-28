using Microsoft.Extensions.Logging;

namespace YTLiveChat.Tools.Checks;

/// <summary>Reports what the library could not read; it logs that and goes on.</summary>
internal sealed class WarningLogger(Action<string> report) : ILogger<YTLiveChatClient>
{
    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter
    )
    {
        if (IsEnabled(logLevel) && exception is not HttpRequestException)
        {
            report($"{formatter(state, exception)} {exception?.Message}");
        }
    }
}
