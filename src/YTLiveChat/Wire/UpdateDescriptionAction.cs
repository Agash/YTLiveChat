namespace YTLiveChat.Wire;

internal sealed record UpdateDescriptionAction
{
    public TextNode? Description { get; init; }
}
