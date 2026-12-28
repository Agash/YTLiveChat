using Microsoft.Extensions.Logging;

namespace YTLiveChat.Internal;

/// <summary>What the parts of a session share.</summary>
/// <param name="Innertube">Makes the requests.</param>
/// <param name="Options">How to read.</param>
/// <param name="Emit">Raises the event the arguments belong to.</param>
/// <param name="WantsMetadata">Whether anyone listens for the stream's metadata.</param>
/// <param name="Time">The clock.</param>
/// <param name="Logger">The log.</param>
internal sealed record SessionContext(
    InnertubeClient Innertube,
    YTLiveChatOptions Options,
    Action<EventArgs> Emit,
    Func<bool> WantsMetadata,
    TimeProvider Time,
    ILogger Logger
)
{
    /// <summary>Waits on the session's clock.</summary>
    public Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken) =>
        Task.Delay(delay, Time, cancellationToken);
}
