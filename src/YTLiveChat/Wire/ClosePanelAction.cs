namespace YTLiveChat.Wire;

internal sealed record ClosePanelAction
{
    public string? TargetPanelId { get; init; }
}
