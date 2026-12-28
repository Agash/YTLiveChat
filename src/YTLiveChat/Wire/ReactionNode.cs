namespace YTLiveChat.Wire;

internal sealed record ReactionNode
{
    public string? UnicodeEmojiId { get; init; }

    public long ReactionCount { get; init; }
}
