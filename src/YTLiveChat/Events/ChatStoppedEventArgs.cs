namespace YTLiveChat.Events;

/// <summary>The chat is no longer read.</summary>
public sealed class ChatStoppedEventArgs : EventArgs
{
    /// <summary>Gets why.</summary>
    public required ChatStopReason Reason { get; init; }

    /// <summary>
    /// Gets the error, for <see cref="ChatStopReason.Failed"/>: a <see cref="LiveChatException"/> when the chat could
    /// not be opened, otherwise the last failure of a request.
    /// </summary>
    public Exception? Error { get; init; }
}
