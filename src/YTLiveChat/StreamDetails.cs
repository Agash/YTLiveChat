namespace YTLiveChat;

/// <summary>
/// Everything a watch page tells about a stream to someone not signed in. YouTube leaves most of it out for addresses
/// of data centers, which it asks to sign in; the title, the channel, the state and the viewers remain.
/// </summary>
public sealed record StreamDetails
{
    /// <summary>Gets the video's id.</summary>
    public required string VideoId { get; init; }

    /// <summary>Gets the title.</summary>
    public required string Title { get; init; }

    /// <summary>Gets a value indicating whether the stream is live, scheduled or over; null for an uploaded video.</summary>
    public StreamStatus? Status { get; init; }

    /// <summary>Gets the id of the channel (<c>UC...</c>).</summary>
    public string? ChannelId { get; init; }

    /// <summary>Gets the channel's name.</summary>
    public string? ChannelTitle { get; init; }

    /// <summary>Gets the channel's handle with its <c>@</c>.</summary>
    public string? ChannelHandle { get; init; }

    /// <summary>Gets the description as plain text.</summary>
    public string? Description { get; init; }

    /// <summary>Gets YouTube's category in English, for example "Gaming".</summary>
    public string? Category { get; init; }

    /// <summary>Gets the tags the channel gave the video.</summary>
    public IReadOnlyList<string> Tags
    {
        get => field ?? [];
        init;
    }

    /// <summary>Gets the largest thumbnail.</summary>
    public Uri? ThumbnailUrl { get; init; }

    /// <summary>Gets when a scheduled stream starts.</summary>
    public DateTimeOffset? ScheduledAt { get; init; }

    /// <summary>Gets when the stream started.</summary>
    public DateTimeOffset? StartedAt { get; init; }

    /// <summary>Gets when the stream ended.</summary>
    public DateTimeOffset? EndedAt { get; init; }

    /// <summary>Gets how long the video of a stream that is over is.</summary>
    public TimeSpan? Duration { get; init; }

    /// <summary>Gets how many people watch now, or wait for the stream to start.</summary>
    public long? ViewerCount { get; init; }

    /// <summary>Gets how often the video was opened, also while the stream is live.</summary>
    public long? ViewCount { get; init; }

    /// <summary>Gets the likes; null when the channel hides them.</summary>
    public long? LikeCount { get; init; }

    /// <summary>Gets a value indicating whether only members of the channel can watch.</summary>
    public bool IsMembersOnly { get; init; }

    /// <summary>Gets a value indicating whether the video can only be found by its link.</summary>
    public bool IsUnlisted { get; init; }

    /// <summary>
    /// Gets why the chat cannot be read; null when it can, live or through
    /// <see cref="IYTLiveChatClient.StreamChatReplayAsync"/>.
    /// </summary>
    public LiveChatFailure? ChatFailure { get; init; }
}
