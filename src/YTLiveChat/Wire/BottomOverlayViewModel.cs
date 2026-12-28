namespace YTLiveChat.Wire;

internal sealed record BottomOverlayViewModel
{
    public IReadOnlyList<ThumbnailBadge>? Badges { get; init; }
}
