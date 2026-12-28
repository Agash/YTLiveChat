namespace YTLiveChat.Wire;

internal sealed record GiftRedemptionRenderer : MessageRenderer
{
    public TextNode? Message { get; init; }
}
