namespace YTLiveChat;

/// <summary>The hearts and emoji viewers sent over the player, summed by YouTube per stretch of time.</summary>
public sealed record ReactionsItem
{
    /// <summary>Gets the key YouTube updates the reactions under.</summary>
    public required string EntityKey { get; init; }

    /// <summary>Gets when YouTube summed them.</summary>
    public DateTimeOffset? UpdatedAt { get; init; }

    /// <summary>Gets the stretches of time, oldest first.</summary>
    public required IReadOnlyList<ReactionBucket> Buckets { get; init; }
}
