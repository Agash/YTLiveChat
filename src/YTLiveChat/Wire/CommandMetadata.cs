namespace YTLiveChat.Wire;

internal sealed record CommandMetadata
{
    public WebCommandMetadata? WebCommandMetadata { get; init; }
}
