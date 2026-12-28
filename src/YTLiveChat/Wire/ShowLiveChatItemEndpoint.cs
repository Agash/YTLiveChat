namespace YTLiveChat.Wire;

internal sealed record ShowLiveChatItemEndpoint
{
    public ItemContainer? Renderer { get; init; }
}
