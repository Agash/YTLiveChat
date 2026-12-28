namespace YTLiveChat.Wire;

internal sealed record ThumbnailViewModel
{
    public ImageNode? Image { get; init; }

    public IReadOnlyList<ThumbnailOverlay>? Overlays { get; init; }
}
