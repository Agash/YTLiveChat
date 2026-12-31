namespace YTLiveChat.Events;

/// <summary>A stream is live: it went live, or was live already when its chat was opened.</summary>
public sealed class LivestreamStartedEventArgs : EventArgs
{
    /// <summary>Gets the video's id.</summary>
    public required string VideoId { get; init; }

    /// <summary>Gets the id of the channel it is on, when the page names it.</summary>
    public string? ChannelId { get; init; }

    /// <summary>
    /// Gets when the stream went live; null when YouTube does not tell, as behind its sign-in check. It can be long ago
    /// for a chat that was opened during the stream.
    /// </summary>
    public DateTimeOffset? StartedAt { get; init; }
}
