namespace YTLiveChat.Wire;

internal sealed record ReactionBucketNode
{
    public long TotalReactions { get; init; }

    public DurationNode? Duration { get; init; }

    // 1 without reactions, and a fraction with some.
    public double IntensityScore { get; init; }

    public IReadOnlyList<ReactionNode>? ReactionsData { get; init; }
}
