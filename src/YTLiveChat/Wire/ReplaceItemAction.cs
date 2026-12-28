namespace YTLiveChat.Wire;

internal sealed record ReplaceItemAction
{
    public string? TargetItemId { get; init; }

    public ItemContainer? ReplacementItem { get; init; }
}
