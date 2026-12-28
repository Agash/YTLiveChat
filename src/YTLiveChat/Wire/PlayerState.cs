namespace YTLiveChat.Wire;

internal sealed record PlayerState
{
    public required string PlayerOffsetMs { get; init; }
}
