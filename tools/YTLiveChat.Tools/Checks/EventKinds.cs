using YTLiveChat.Events;

namespace YTLiveChat.Tools.Checks;

/// <summary>Every kind of thing the library tells about a chat.</summary>
internal static class EventKinds
{
    public static IReadOnlyList<(string Name, Func<EventArgs, bool> Matches)> All { get; } =
    [
        ("Text message", static a =>
            a is ChatReceivedEventArgs { ChatItem: { Superchat: null, MembershipDetails: null } }
        ),
        ("Message with an emoji of the channel", static a =>
            Item(a)?.Message.Any(static p => p is EmojiPart { IsCustomEmoji: true, Url: not null })
            == true
        ),
        ("Message with a standard emoji", static a =>
            Item(a)?.Message.Any(static p => p is EmojiPart { IsCustomEmoji: false }) == true
        ),
        ("Message with a link", static a =>
            Item(a)?.Message.Any(static p => p is TextPart { Url: not null }) == true
        ),
        ("Author: owner", static a => Item(a)?.Author.IsOwner == true),
        ("Author: moderator", static a => Item(a)?.Author.IsModerator == true),
        ("Author: verified", static a => Item(a)?.Author.IsVerified == true),
        ("Author: member with badge", static a =>
            Item(a)?.Author is { IsMember: true, Badge: not null }
        ),
        ("Author: rank", static a => Item(a)?.ViewerLeaderboardRank is not null),
        ("Super Chat", static a =>
            Item(a)?.Superchat is { Sticker: null, AmountValue: > 0, Currency: not null }
        ),
        ("Super Sticker", static a =>
            Item(a)?.Superchat is { Sticker.Url: not null, AmountValue: > 0 }
        ),
        ("Ticker entry", static a => Item(a)?.IsTicker == true),
        ("Membership: new", static a => Membership(a) is { EventType: MembershipEventType.New }),
        ("Membership: milestone", static a =>
            Membership(a) is { EventType: MembershipEventType.Milestone, MilestoneMonths: > 0 }
        ),
        ("Membership: upgrade", static a =>
            Membership(a) is { EventType: MembershipEventType.Upgraded, LevelName: not null }
        ),
        ("Membership: given", static a =>
            Membership(a) is { EventType: MembershipEventType.GiftPurchase, GiftCount: > 0 }
        ),
        ("Membership: received", static a =>
            Membership(a)
                is { EventType: MembershipEventType.GiftRedemption, GifterUsername: not null }
        ),
        ("Gift", static a => a is GiftReceivedEventArgs { Gift.GiftKey: not null }),
        ("Gift sent again", static a => a is GiftComboUpdatedEventArgs { ComboCount: > 1 }),
        ("Poll opened", static a =>
            a is PollUpdatedEventArgs { Poll: { IsNew: true, Choices.Count: > 1 } }
        ),
        ("Poll with votes", static a => a is PollUpdatedEventArgs { Poll.TotalVotes: > 0 }),
        ("Poll closed", static a => a is PollClosedEventArgs),
        ("Banner: pinned message", static a =>
            a is BannerAddedEventArgs { Banner: PinnedMessageBannerItem }
        ),
        ("Banner: redirect", static a => a is BannerAddedEventArgs { Banner: RedirectBannerItem }),
        ("Banner: raid", static a => a is BannerAddedEventArgs { Banner: RaidBannerItem }),
        ("Banner: chat summary", static a =>
            a is BannerAddedEventArgs { Banner: ChatSummaryBannerItem }
        ),
        ("Banner: questions", static a =>
            a is BannerAddedEventArgs { Banner: CallForQuestionsBannerItem }
        ),
        ("Banner removed", static a => a is BannerRemovedEventArgs),
        ("Entry deleted", static a => a is ChatItemDeletedEventArgs),
        ("All of an author deleted", static a => a is ChatItemsDeletedByAuthorEventArgs),
        ("Entry replaced", static a => a is ChatItemReplacedEventArgs),
        ("Notice: guidelines", static a => IsNotice(a, EngagementMessageType.CommunityGuidelines)),
        ("Notice: subscribers only", static a =>
            IsNotice(a, EngagementMessageType.SubscribersOnly)
        ),
        ("Notice: poll result", static a => IsNotice(a, EngagementMessageType.PollResult)),
        ("Chat mode changed", static a => a is ChatModeChangedEventArgs),
        ("Creator goal", static a =>
            a is CreatorGoalReceivedEventArgs { CreatorGoal.TargetCount: > 0 }
        ),
        ("Reactions", static a => a is ReactionsReceivedEventArgs),
        ("Replies to a Super Chat", static a => a is ReplyCountReceivedEventArgs),
        ("Metadata: viewers", static a =>
            a is StreamMetadataUpdatedEventArgs { Metadata.ViewerCount: not null }
        ),
        ("Metadata: likes", static a =>
            a is StreamMetadataUpdatedEventArgs { Metadata.LikeCount: not null }
        ),
        ("Stream is live", static a => a is LivestreamStartedEventArgs),
        ("Stream ended", static a =>
            a is LivestreamEndedEventArgs { Reason: LivestreamEndReason.ChatClosed }
        ),
    ];

    /// <summary>Gets the kinds that mean something was not understood.</summary>
    public static IReadOnlyList<(string Name, Func<EventArgs, bool> Matches)> Unknown { get; } =
    [
        ("Membership of an unknown kind", static a =>
            Membership(a) is { EventType: MembershipEventType.Unknown }
        ),
        ("Super Chat without an amount", static a => Item(a)?.Superchat is { AmountValue: null }),
        ("Super Chat without a currency", static a => Item(a)?.Superchat is { Currency: null }),
        ("Gift without a key", static a => a is GiftReceivedEventArgs { Gift.GiftKey: null }),
        ("Notice of an unknown kind", static a => IsNotice(a, EngagementMessageType.Unknown)),
        ("Unknown chat mode", static a =>
            a is ChatModeChangedEventArgs { Change.Mode: ChatMode.Unknown }
        ),
        ("Author without a channel", static a => Item(a) is { Author.ChannelId: "" }),
    ];

    private static ChatItem? Item(EventArgs args) => (args as ChatReceivedEventArgs)?.ChatItem;

    private static MembershipDetails? Membership(EventArgs args) => Item(args)?.MembershipDetails;

    private static bool IsNotice(EventArgs args, EngagementMessageType type) =>
        args is EngagementMessageReceivedEventArgs e && e.Engagement.MessageType == type;
}
