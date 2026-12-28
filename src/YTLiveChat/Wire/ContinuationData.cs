namespace YTLiveChat.Wire;

internal sealed record ContinuationData
{
    public string? Continuation { get; init; }

    public int TimeoutMs { get; init; }
}
