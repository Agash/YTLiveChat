namespace YTLiveChat.Wire;

internal sealed record BannerContents
{
    public TextMessageRenderer? LiveChatTextMessageRenderer { get; init; }

    public RedirectRenderer? LiveChatBannerRedirectRenderer { get; init; }

    public ChatSummaryRenderer? LiveChatBannerChatSummaryRenderer { get; init; }

    public QuestionsRenderer? LiveChatCallForQuestionsRenderer { get; init; }
}
