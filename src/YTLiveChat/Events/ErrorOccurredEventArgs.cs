namespace YTLiveChat.Events;

/// <summary>Something failed; <see cref="IYTLiveChatClient.ErrorOccurred"/> tells what happens next.</summary>
public sealed class ErrorOccurredEventArgs : EventArgs
{
    /// <summary>Gets the error.</summary>
    public required Exception Error { get; init; }
}
