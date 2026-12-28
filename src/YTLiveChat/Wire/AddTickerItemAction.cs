namespace YTLiveChat.Wire;

internal sealed record AddTickerItemAction
{
    public TickerItemContainer? Item { get; init; }
}
