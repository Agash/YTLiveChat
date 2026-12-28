namespace YTLiveChat;

/// <summary>The reactions within one stretch of time.</summary>
public sealed record ReactionBucket
{
    /// <summary>Gets how many were sent.</summary>
    public long TotalReactions { get; init; }

    /// <summary>Gets the length of the stretch.</summary>
    public TimeSpan Duration { get; init; }

    /// <summary>Gets how often each emoji was sent.</summary>
    public IReadOnlyList<ReactionCount> Reactions { get; init; } = [];

    /// <summary>Gets how lively YouTube's player shows them, up to 1.</summary>
    public double IntensityScore { get; init; }
}
