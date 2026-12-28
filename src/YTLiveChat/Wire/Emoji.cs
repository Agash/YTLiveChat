namespace YTLiveChat.Wire;

internal sealed record Emoji
{
    public string? EmojiId { get; init; }

    public IReadOnlyList<string>? Shortcuts { get; init; }

    public IReadOnlyList<string>? SearchTerms { get; init; }

    public ImageNode? Image { get; init; }

    public bool IsCustomEmoji { get; init; }
}
