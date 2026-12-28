namespace YTLiveChat.Wire;

internal sealed record VideoDetails
{
    public string? Title { get; init; }

    public string? ShortDescription { get; init; }

    public string? ChannelId { get; init; }

    public string? Author { get; init; }

    public IReadOnlyList<string>? Keywords { get; init; }

    public ImageNode? Thumbnail { get; init; }

    public long? LengthSeconds { get; init; }

    public long? ViewCount { get; init; }

    public bool IsLive { get; init; }

    public bool IsUpcoming { get; init; }
}
