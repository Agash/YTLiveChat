namespace YTLiveChat;

/// <summary>An emoji in a text: a Unicode one, or one of the channel's or YouTube's own.</summary>
public sealed record EmojiPart : MessagePart
{
    /// <summary>
    /// Gets the emoji as text: the character for a Unicode emoji, the shortcut (<c>:_wave:</c>) for a custom one.
    /// </summary>
    public required string EmojiText { get; init; }

    /// <summary>Gets the image, when YouTube names one.</summary>
    public Uri? Url { get; init; }

    /// <summary>Gets the shortcut or a search term that describes the emoji.</summary>
    public string? Alt { get; init; }

    /// <summary>Gets a value indicating whether the emoji is one of the channel's or YouTube's own.</summary>
    public bool IsCustomEmoji { get; init; }

    /// <summary>The emoji as text.</summary>
    /// <returns>The text.</returns>
    public override string ToString() => EmojiText;
}
