using YTLiveChat.Wire;

namespace YTLiveChat.Reading;

/// <summary>Reads messages, Super Chats, Super Stickers and membership events.</summary>
internal static class ChatItemReader
{
    /// <summary>The chat item an action adds, to the chat or to the ticker above it; null for any other action.</summary>
    public static ChatItem? Read(ChatAction action, DateTimeOffset now)
    {
        if (action.AddChatItemAction?.Item is { } item)
        {
            return Read(item, ticker: null, now);
        }

        TickerItemRenderer? ticker = TickerOf(action);
        return ticker?.ShowItemEndpoint?.ShowLiveChatItemEndpoint?.Renderer is { } pinned
            ? Read(pinned, ticker, now)
            : null;
    }

    /// <summary>The chat item in a container; null when it holds something else.</summary>
    public static ChatItem? Read(
        ItemContainer container,
        TickerItemRenderer? ticker,
        DateTimeOffset now
    )
    {
        MessageRenderer? item = container.LiveChatTextMessageRenderer
            ?? container.LiveChatPaidMessageRenderer
            ?? container.LiveChatPaidStickerRenderer
            ?? container.LiveChatMembershipItemRenderer
            ?? container.LiveChatSponsorshipsGiftPurchaseAnnouncementRenderer
            ?? (MessageRenderer?)container.LiveChatSponsorshipsGiftRedemptionAnnouncementRenderer;
        // A gift paid with Jewels is pinned as a sticker without an amount; its own message carries the gift.
        if (
            item is null or PaidStickerRenderer { PurchaseAmountText: null }
            || (item.Id ?? ticker?.Id) is not { } id
        )
        {
            return null;
        }

        Author author = AuthorReader.Read(item, ticker);
        MembershipDetails? membership = MembershipReader.Read(item, author);
        if (membership?.EventType is not (null or MembershipEventType.GiftPurchase))
        {
            author = author with { IsMember = true };
        }

        return new ChatItem
        {
            Id = id,
            Timestamp = Texts.ToTime(item.TimestampUsec, now),
            Author = author,
            Message = MessageOf(item).ToParts(),
            Superchat = SuperchatOf(item),
            MembershipDetails = membership,
            ViewerLeaderboardRank = RankOf(item),
            IsTicker = ticker is not null,
        };
    }

    /// <summary>The entry an action adds to the ticker.</summary>
    public static TickerItemRenderer? TickerOf(ChatAction action) =>
        action.AddLiveChatTickerItemAction?.Item is { } item
            ? item.LiveChatTickerPaidMessageItemRenderer
                ?? item.LiveChatTickerPaidStickerItemRenderer
                ?? item.LiveChatTickerSponsorItemRenderer
            : null;

    private static TextNode? MessageOf(MessageRenderer item) =>
        item switch
        {
            TextMessageRenderer text => text.Message,
            PaidMessageRenderer paid => paid.Message,
            // "Welcome to ..." stands in for a message; a milestone has the member's own or none.
            MembershipRenderer { HeaderPrimaryText: null } membership => membership.HeaderSubtext,
            MembershipRenderer milestone => milestone.Message,
            GiftRedemptionRenderer redemption => redemption.Message,
            _ => null,
        };

    private static Superchat? SuperchatOf(MessageRenderer item)
    {
        if (item is PaidMessageRenderer message)
        {
            string amount = message.PurchaseAmountText.ToPlainText() ?? string.Empty;
            (decimal? value, string? currency) = Money.Read(amount);
            return new Superchat
            {
                AmountString = amount,
                AmountValue = value,
                Currency = currency,
                BodyBackgroundColor = Texts.ToHexColor(message.BodyBackgroundColor ?? 0),
                BodyTextColor = Texts.ToHexColor(message.BodyTextColor),
                HeaderBackgroundColor = Texts.ToHexColor(message.HeaderBackgroundColor),
                HeaderTextColor = Texts.ToHexColor(message.HeaderTextColor),
                AuthorNameTextColor = Texts.ToHexColor(message.AuthorNameTextColor),
                ReplyCountEntityKey = message
                    .ReplyButton
                    ?.PdgReplyButtonViewModel
                    ?.ReplyCountEntityKey,
            };
        }

        if (item is PaidStickerRenderer sticker)
        {
            string amount = sticker.PurchaseAmountText.ToPlainText() ?? string.Empty;
            (decimal? value, string? currency) = Money.Read(amount);
            return new Superchat
            {
                AmountString = amount,
                AmountValue = value,
                Currency = currency,
                BodyBackgroundColor = Texts.ToHexColor(sticker.BackgroundColor ?? 0),
                AuthorNameTextColor = Texts.ToHexColor(sticker.AuthorNameTextColor),
                Sticker = sticker.Sticker.ToImage(
                    sticker.Sticker?.Accessibility?.AccessibilityData?.Label
                ),
            };
        }

        return null;
    }

    // "#1" on a button before a message, or on a Super Chat's badge.
    private static int? RankOf(MessageRenderer item)
    {
        string? title = item switch
        {
            TextMessageRenderer { BeforeContentButtons: [var button, ..] } => button
                .ButtonViewModel
                ?.Title,
            PaidMessageRenderer paid => paid.LeaderboardBadge?.ButtonViewModel?.Title,
            _ => null,
        };
        return title is ['#', .. var rank] ? Numbers.Whole(rank) : null;
    }
}
