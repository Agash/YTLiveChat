namespace YTLiveChat.Wire;

/// <summary>An entry of the streams tab as some channels still get it.</summary>
internal sealed record VideoRenderer
{
    public string? VideoId { get; init; }

    public TextNode? Title { get; init; }

    public ImageNode? Thumbnail { get; init; }

    public IReadOnlyList<TimeStatusOverlay>? ThumbnailOverlays { get; init; }

    public TextNode? ViewCountText { get; init; }

    public UpcomingEventData? UpcomingEventData { get; init; }

    public TextNode? PublishedTimeText { get; init; }

    public TextNode? LengthText { get; init; }
}
