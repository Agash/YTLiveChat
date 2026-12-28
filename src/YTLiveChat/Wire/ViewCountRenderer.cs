namespace YTLiveChat.Wire;

internal sealed record ViewCountRenderer
{
    public bool IsLive { get; init; }

    public long? OriginalViewCount { get; init; }
}
