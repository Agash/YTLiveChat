using YTLiveChat.Wire;

namespace YTLiveChat.Reading;

/// <summary>Reads the banners at the top of the chat.</summary>
internal static class BannerReader
{
    /// <summary>The banner an action adds; null for any other action and for a banner of an unknown kind.</summary>
    public static BannerItem? Read(ChatAction action, DateTimeOffset now) =>
        action.AddBannerToLiveChatCommand?.BannerRenderer?.LiveChatBannerRenderer
            is { ActionId: { } id, Contents: { } contents } banner
            ? contents switch
            {
                { LiveChatTextMessageRenderer: { } message } => Pinned(id, banner, message, now),
                { LiveChatBannerRedirectRenderer: { } redirect } => Redirect(id, redirect),
                { LiveChatCallForQuestionsRenderer: { } questions } =>
                    new CallForQuestionsBannerItem
                    {
                        ActionId = id,
                        Message = questions.QuestionMessage.ToParts(),
                        CreatorHandle = questions.CreatorAuthorName.ToPlainText(),
                        CreatorAvatar = questions.CreatorAvatar.ToImage(
                            questions.CreatorAuthorName.ToPlainText()
                        ),
                        FeatureLabel = questions.FeatureLabel.ToPlainText(),
                    },
                { LiveChatBannerChatSummaryRenderer: { } summary } => new ChatSummaryBannerItem
                {
                    ActionId = id,
                    SummaryId = summary.LiveChatSummaryId,
                    Message = summary.ChatSummary.ToParts(),
                },
                _ => null,
            }
            : null;

    private static PinnedMessageBannerItem? Pinned(
        string id,
        BannerRenderer banner,
        TextMessageRenderer message,
        DateTimeOffset now
    ) =>
        ChatItemReader.Read(
            new ItemContainer { LiveChatTextMessageRenderer = message },
            ticker: null,
            now
        )
            is { } item
            ? new PinnedMessageBannerItem
            {
                ActionId = id,
                Item = item,
                PinnedBy = banner.Header?.LiveChatBannerHeaderRenderer?.Text.ToPlainText(),
            }
            : null;

    // Both name the other channel in bold. A redirect's button ("Go now") leads to a stream, a raid's ("Learn more") to
    // a help page.
    private static BannerItem Redirect(string id, RedirectRenderer redirect)
    {
        string handle = redirect
            .BannerMessage?.Runs?.FirstOrDefault(static run =>
                run.Bold && run.Text is { Length: > 0 }
            )
            ?.Text
            ?? string.Empty;
        ChatImage? photo = redirect.AuthorPhoto.ToImage(handle);
        IReadOnlyList<MessagePart> message = redirect.BannerMessage.ToParts();
        return
            redirect.InlineActionButton?.ButtonRenderer?.Command?.WatchEndpoint?.VideoId
                is { } video
            ? new RedirectBannerItem
            {
                ActionId = id,
                ChannelHandle = handle,
                VideoId = video,
                ChannelPhoto = photo,
                Message = message,
            }
            : new RaidBannerItem
            {
                ActionId = id,
                ChannelHandle = handle,
                ChannelPhoto = photo,
                Message = message,
            };
    }
}
