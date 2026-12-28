using YTLiveChat.Wire;

namespace YTLiveChat.Reading;

/// <summary>Reads who is behind an entry of the chat.</summary>
internal static class AuthorReader
{
    /// <summary>The author of an entry, with what only the ticker tells about them.</summary>
    public static Author Read(MessageRenderer item, TickerItemRenderer? ticker)
    {
        // An entry for given memberships names the giver in its header.
        SponsorshipsHeaderRenderer? giver = (item as GiftPurchaseRenderer)
            ?.Header
            ?.LiveChatSponsorshipsHeaderRenderer;
        string? tickerHandle = HandleOf(ticker);
        string name = (giver?.AuthorName ?? item.AuthorName).ToPlainText()
            ?? tickerHandle
            ?? string.Empty;
        Author author = new()
        {
            Name = name,
            Handle = Texts.ToHandle(name) ?? tickerHandle,
            ChannelId = item.AuthorExternalChannelId
                ?? ticker?.AuthorExternalChannelId
                ?? string.Empty,
            Thumbnail = (giver?.AuthorPhoto ?? item.AuthorPhoto).ToImage(name)
                ?? (ticker?.AuthorPhoto ?? ticker?.SponsorPhoto).ToImage(name),
        };
        foreach (AuthorBadge badge in giver?.AuthorBadges ?? item.AuthorBadges ?? [])
        {
            author = Add(author, badge.LiveChatAuthorBadgeRenderer);
        }

        return author;
    }

    private static string? HandleOf(TickerItemRenderer? ticker) =>
        Texts.ToHandle(ticker?.AuthorUsername.ToPlainText())
        ?? Texts.ToHandle(ticker?.AuthorPhoto?.Accessibility?.AccessibilityData?.Label);

    // A badge with an image of its own is the channel's membership badge; YouTube draws the others itself.
    private static Author Add(Author author, AuthorBadgeRenderer? badge)
    {
        if (badge?.CustomThumbnail is { } image)
        {
            string label = badge.Tooltip
                ?? badge.Accessibility?.AccessibilityData?.Label
                ?? string.Empty;
            return author with
            {
                IsMember = true,
                Badge = author.Badge
                    ?? new Badge { Label = label, Thumbnail = image.ToImage(label) },
            };
        }

        return badge?.Icon?.IconType switch
        {
            "OWNER" => author with { IsOwner = true },
            "MODERATOR" => author with { IsModerator = true },
            "VERIFIED" => author with { IsVerified = true },
            _ => author,
        };
    }
}
