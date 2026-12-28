namespace YTLiveChat.Wire;

internal sealed record ButtonContainer
{
    public ButtonRenderer? ButtonRenderer { get; init; }

    public ButtonViewModel? ButtonViewModel { get; init; }
}
