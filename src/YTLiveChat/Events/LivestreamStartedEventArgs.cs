namespace YTLiveChat.Events;

/// <summary>A stream is live.</summary>
public sealed class LivestreamStartedEventArgs : EventArgs
{
    /// <summary>Gets the video's id.</summary>
    public required string VideoId { get; init; }

    /// <summary>Gets the id of the channel it is on, when the page names it.</summary>
    public string? ChannelId { get; init; }
}
