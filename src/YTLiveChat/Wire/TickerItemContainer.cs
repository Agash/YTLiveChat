namespace YTLiveChat.Wire;

internal sealed record TickerItemContainer
{
    public TickerItemRenderer? LiveChatTickerPaidMessageItemRenderer { get; init; }

    public TickerItemRenderer? LiveChatTickerPaidStickerItemRenderer { get; init; }

    public TickerItemRenderer? LiveChatTickerSponsorItemRenderer { get; init; }
}
