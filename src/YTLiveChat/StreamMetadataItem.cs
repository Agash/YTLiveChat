namespace YTLiveChat;

/// <summary>
/// What the watch page shows around a stream. YouTube sends only what changed, so what an update leaves out is null
/// and its last value still holds.
/// </summary>
public sealed record StreamMetadataItem
{
    /// <summary>Gets the video's id.</summary>
    public required string VideoId { get; init; }

    /// <summary>
    /// Gets a value indicating whether YouTube counts people watching now. It also does in the waiting room of a
    /// scheduled stream; <see cref="IYTLiveChatClient.LivestreamStarted"/> tells the two apart.
    /// </summary>
    public bool? IsLive { get; init; }

    /// <summary>Gets how many people watch or wait, while <see cref="IsLive"/>.</summary>
    public long? ViewerCount { get; init; }

    /// <summary>Gets the total views, once the stream is over.</summary>
    public long? ViewCount { get; init; }

    /// <summary>Gets the likes.</summary>
    public long? LikeCount { get; init; }

    /// <summary>Gets the title.</summary>
    public string? Title { get; init; }

    /// <summary>Gets the description as plain text.</summary>
    public string? Description { get; init; }

    /// <summary>Gets YouTube's date line: "Started streaming 5 minutes ago".</summary>
    public string? DateText { get; init; }
}
