namespace YTLiveChat.Wire;

internal sealed record ContinuationNode
{
    public ContinuationData? ReloadContinuationData { get; init; }

    public ContinuationData? InvalidationContinuationData { get; init; }

    public ContinuationData? TimedContinuationData { get; init; }

    public ContinuationData? LiveChatReplayContinuationData { get; init; }
}
