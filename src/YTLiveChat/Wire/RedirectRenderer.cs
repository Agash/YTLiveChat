namespace YTLiveChat.Wire;

internal sealed record RedirectRenderer
{
    public TextNode? BannerMessage { get; init; }

    public ImageNode? AuthorPhoto { get; init; }

    public ButtonContainer? InlineActionButton { get; init; }
}
