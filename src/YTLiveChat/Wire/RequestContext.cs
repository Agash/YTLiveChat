namespace YTLiveChat.Wire;

internal sealed record RequestContext
{
    public required ClientInfo Client { get; init; }
}
