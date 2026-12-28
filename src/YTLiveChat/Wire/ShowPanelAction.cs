namespace YTLiveChat.Wire;

internal sealed record ShowPanelAction
{
    public PanelContainer? PanelToShow { get; init; }
}
