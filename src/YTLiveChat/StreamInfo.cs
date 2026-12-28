namespace YTLiveChat;

/// <summary>An entry of a channel's streams tab.</summary>
public sealed record StreamInfo
{
    /// <summary>Gets the video's id.</summary>
    public required string VideoId { get; init; }

    /// <summary>Gets the title.</summary>
    public required string Title { get; init; }

    /// <summary>Gets the largest thumbnail.</summary>
    public Uri? ThumbnailUrl { get; init; }

    /// <summary>Gets a value indicating whether the stream is live, scheduled or over.</summary>
    public required StreamStatus Status { get; init; }

    /// <summary>
    /// Gets how many people watch a live stream or wait for a scheduled one, as exact as YouTube writes it (1,200 for
    /// "1.2K"); null once it is over.
    /// </summary>
    public long? ViewerCount { get; init; }

    /// <summary>
    /// Gets the views of a stream that is over, as exact as YouTube writes them (132,000 for "132K"); null for the
    /// others, and where YouTube shows none, as for some streams for members.
    /// </summary>
    public long? ViewCount { get; init; }

    /// <summary>Gets when a scheduled stream starts.</summary>
    public DateTimeOffset? ScheduledAt { get; init; }

    /// <summary>Gets how long ago a stream that is over was, as YouTube writes it: "Streamed 3 days ago".</summary>
    public string? PublishedTimeText { get; init; }

    /// <summary>Gets how long a stream that is over took.</summary>
    public TimeSpan? Duration { get; init; }
}
