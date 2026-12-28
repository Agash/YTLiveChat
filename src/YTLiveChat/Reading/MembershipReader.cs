using YTLiveChat.Wire;

namespace YTLiveChat.Reading;

/// <summary>Reads membership events.</summary>
internal static class MembershipReader
{
    /// <summary>The membership event of an entry; null when it is none.</summary>
    public static MembershipDetails? Read(MessageRenderer item, Author author) =>
        item switch
        {
            MembershipRenderer membership => OfMember(membership, author),
            GiftPurchaseRenderer purchase => OfGiver(purchase, author),
            GiftRedemptionRenderer redemption => new MembershipDetails
            {
                EventType = MembershipEventType.GiftRedemption,
                MembershipBadgeLabel = author.Badge?.Label,
                HeaderPrimaryText = redemption.Message.ToPlainText(),
                // "received a gift membership by ", "@name"; the giver's name is the last run where it is no handle.
                GifterUsername = redemption.Message.Handle()
                    ?? (redemption.Message?.Runs is [.., var last] ? last.Text?.Trim() : null),
                RecipientUsername = author.Name,
            },
            _ => null,
        };

    // Only a milestone has a headline ("Member for ", "68", " months"), and the level under it. The others have one
    // line with the level in the middle: "Welcome to ", "Level", "!" or "Upgraded membership to ", "Level", "!". An
    // upgrade differs from a new membership only in these words.
    private static MembershipDetails OfMember(MembershipRenderer item, Author author)
    {
        string? headline = item.HeaderPrimaryText.ToPlainText();
        string? line = item.HeaderSubtext.ToPlainText();
        MembershipDetails details = new()
        {
            EventType = MembershipEventType.Unknown,
            MembershipBadgeLabel = author.Badge?.Label,
            HeaderPrimaryText = headline,
            HeaderSubtext = line,
        };
        if (!string.IsNullOrWhiteSpace(headline))
        {
            return details with
            {
                EventType = MembershipEventType.Milestone,
                LevelName = string.IsNullOrWhiteSpace(line) ? null : line.Trim(),
                MilestoneMonths = item.HeaderPrimaryText.Number(),
            };
        }

        string? upgraded = line.After("Upgraded membership to ");
        string? joined = line.After("Welcome to ");
        string? level = item.HeaderSubtext?.Runs is [_, { Text: { } middle }, _]
            ? middle.Trim()
            : WithoutMark(upgraded ?? joined);
        return details with
        {
            EventType = (upgraded, joined) switch
            {
                (not null, _) => MembershipEventType.Upgraded,
                (_, not null) => MembershipEventType.New,
                _ when IsNew(line) || IsNew(author.Badge?.Label) => MembershipEventType.New,
                _ => MembershipEventType.Unknown,
            },
            LevelName = level,
        };
    }

    private static bool IsNew(string? text) =>
        text?.StartsWith("New member", StringComparison.Ordinal) == true;

    private static MembershipDetails OfGiver(GiftPurchaseRenderer item, Author author)
    {
        TextNode? headline = item.Header?.LiveChatSponsorshipsHeaderRenderer?.PrimaryText;
        return new MembershipDetails
        {
            EventType = MembershipEventType.GiftPurchase,
            MembershipBadgeLabel = author.Badge?.Label,
            HeaderPrimaryText = headline.ToPlainText(),
            GifterUsername = author.Name,
            GiftCount = headline.Number() ?? 1,
        };
    }

    // One mark ends the sentence; a level may end in one of its own ("Rat Boss!").
    private static string? WithoutMark(string? text) => text is [.. var level, '!'] ? level : text;
}
