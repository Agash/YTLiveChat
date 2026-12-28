namespace YTLiveChat.Events;

/// <summary>The chat is read again after requests had failed.</summary>
public sealed class ChatRecoveredEventArgs : EventArgs
{
    /// <summary>Gets the video's id.</summary>
    public required string VideoId { get; init; }
}
