namespace YTLiveChat.Wire;

internal sealed record AddItemAction
{
    public ItemContainer? Item { get; init; }
}
