namespace YTLiveChat.Wire;

internal sealed record ViewMenuItem
{
    public string? Title { get; init; }

    public bool Selected { get; init; }

    public ContinuationNode? Continuation { get; init; }
}
