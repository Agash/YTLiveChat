namespace YTLiveChat.Wire;

internal sealed record SponsorshipsHeaderRenderer
{
    public TextNode? AuthorName { get; init; }

    public ImageNode? AuthorPhoto { get; init; }

    public IReadOnlyList<AuthorBadge>? AuthorBadges { get; init; }

    public TextNode? PrimaryText { get; init; }
}
