namespace YTLiveChat.Wire;

internal sealed record RemoveItemAction
{
    public string? TargetItemId { get; init; }
}
