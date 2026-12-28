namespace YTLiveChat.Wire;

internal sealed record GiftPurchaseRenderer : MessageRenderer
{
    public SponsorshipsHeader? Header { get; init; }
}
