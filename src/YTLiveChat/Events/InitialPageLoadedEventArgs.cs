namespace YTLiveChat.Events;

/// <summary>A stream was found and its chat is about to be read.</summary>
public sealed class InitialPageLoadedEventArgs : EventArgs
{
    /// <summary>Gets the video's id.</summary>
    public required string VideoId { get; init; }

    /// <summary>Gets the id of the channel it is on, when the page names it.</summary>
    public string? ChannelId { get; init; }
}
