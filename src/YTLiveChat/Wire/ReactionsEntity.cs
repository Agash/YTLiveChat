namespace YTLiveChat.Wire;

internal sealed record ReactionsEntity
{
    public IReadOnlyList<ReactionBucketNode>? ReactionBuckets { get; init; }

    public long? UpdateTimeUsec { get; init; }
}
