namespace YTLiveChat.Wire;

internal sealed record AuthorBadgeRenderer
{
    public ImageNode? CustomThumbnail { get; init; }

    public string? Tooltip { get; init; }

    public Accessibility? Accessibility { get; init; }

    public Icon? Icon { get; init; }
}
