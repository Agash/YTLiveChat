namespace YTLiveChat.Wire;

internal sealed record UpdateTitleAction
{
    public TextNode? Title { get; init; }
}
