namespace YTLiveChat.Wire;

/// <summary>What every entry somebody wrote has.</summary>
internal abstract record MessageRenderer
{
    public string? Id { get; init; }

    public long? TimestampUsec { get; init; }

    public TextNode? AuthorName { get; init; }

    public ImageNode? AuthorPhoto { get; init; }

    public IReadOnlyList<AuthorBadge>? AuthorBadges { get; init; }

    public string? AuthorExternalChannelId { get; init; }
}
