namespace YTLiveChat.Wire;

internal sealed record PrimaryInfoRenderer
{
    public TextNode? Title { get; init; }

    public TextNode? DateText { get; init; }

    public IReadOnlyList<VideoBadge>? Badges { get; init; }

    public ViewCountContainer? ViewCount { get; init; }
}
