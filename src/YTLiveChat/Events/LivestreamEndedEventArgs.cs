namespace YTLiveChat.Events;

/// <summary>A stream that was live no longer is.</summary>
public sealed class LivestreamEndedEventArgs : EventArgs
{
    /// <summary>Gets the video's id.</summary>
    public required string VideoId { get; init; }

    /// <summary>Gets why it counts as ended.</summary>
    public required LivestreamEndReason Reason { get; init; }
}
