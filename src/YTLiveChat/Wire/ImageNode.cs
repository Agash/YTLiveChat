namespace YTLiveChat.Wire;

/// <summary>An image: renderers call its sizes "thumbnails", view models "sources".</summary>
internal sealed record ImageNode
{
    public IReadOnlyList<ImageSource>? Thumbnails { get; init; }

    public IReadOnlyList<ImageSource>? Sources { get; init; }

    public Accessibility? Accessibility { get; init; }
}
