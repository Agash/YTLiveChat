namespace YTLiveChat;

/// <summary>How many viewers replied to a Super Chat.</summary>
public sealed record ReplyCountItem
{
    /// <summary>Gets the key, which the Super Chat names in <see cref="Superchat.ReplyCountEntityKey"/>.</summary>
    public required string EntityKey { get; init; }

    /// <summary>Gets the number of replies.</summary>
    public long Count { get; init; }
}
