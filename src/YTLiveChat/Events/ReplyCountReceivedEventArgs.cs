namespace YTLiveChat.Events;

/// <summary>The number of replies to a Super Chat changed.</summary>
public sealed class ReplyCountReceivedEventArgs : EventArgs
{
    /// <summary>Gets the number and which Super Chat it belongs to.</summary>
    public required ReplyCountItem ReplyCount { get; init; }
}
