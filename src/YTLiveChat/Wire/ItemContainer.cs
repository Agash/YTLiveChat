namespace YTLiveChat.Wire;

/// <summary>The item of an action; one property is set, the one that names its kind.</summary>
internal sealed record ItemContainer
{
    public TextMessageRenderer? LiveChatTextMessageRenderer { get; init; }

    public PaidMessageRenderer? LiveChatPaidMessageRenderer { get; init; }

    public PaidStickerRenderer? LiveChatPaidStickerRenderer { get; init; }

    public MembershipRenderer? LiveChatMembershipItemRenderer { get; init; }

    public GiftPurchaseRenderer? LiveChatSponsorshipsGiftPurchaseAnnouncementRenderer { get; init; }

    public GiftRedemptionRenderer? LiveChatSponsorshipsGiftRedemptionAnnouncementRenderer { get; init; }

    public EngagementRenderer? LiveChatViewerEngagementMessageRenderer { get; init; }

    public ModeChangeRenderer? LiveChatModeChangeMessageRenderer { get; init; }

    public GiftMessageViewModel? GiftMessageViewModel { get; init; }
}
