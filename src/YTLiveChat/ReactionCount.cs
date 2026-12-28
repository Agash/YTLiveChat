namespace YTLiveChat;

/// <summary>How often one emoji was sent as a reaction.</summary>
public sealed record ReactionCount
{
    /// <summary>Gets the emoji.</summary>
    public required string Emoji { get; init; }

    /// <summary>Gets how often it was sent.</summary>
    public long Count { get; init; }
}
