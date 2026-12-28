namespace YTLiveChat;

/// <summary>
/// A banner at the top of the chat: a <see cref="PinnedMessageBannerItem"/>, a <see cref="RedirectBannerItem"/>, a
/// <see cref="RaidBannerItem"/>, a <see cref="CallForQuestionsBannerItem"/> or a <see cref="ChatSummaryBannerItem"/>.
/// </summary>
public closed record BannerItem
{
    /// <summary>Gets the banner's id, which <see cref="IYTLiveChatClient.BannerRemoved"/> names again.</summary>
    public required string ActionId { get; init; }
}
