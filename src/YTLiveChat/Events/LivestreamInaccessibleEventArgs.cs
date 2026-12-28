namespace YTLiveChat.Events;

/// <summary>The followed channel has a stream whose chat cannot be read.</summary>
public sealed class LivestreamInaccessibleEventArgs : EventArgs
{
    /// <summary>Gets the video's id.</summary>
    public required string VideoId { get; init; }

    /// <summary>Gets why the chat cannot be read.</summary>
    public required LiveChatFailure Failure { get; init; }
}
