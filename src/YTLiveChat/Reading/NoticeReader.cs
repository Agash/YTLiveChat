using YTLiveChat.Wire;

namespace YTLiveChat.Reading;

/// <summary>Reads YouTube's own notices between the messages.</summary>
internal static class NoticeReader
{
    /// <summary>The notice in a container; null when it holds something else.</summary>
    public static EngagementItem? ReadEngagement(ItemContainer? container, DateTimeOffset now)
    {
        if (container?.LiveChatViewerEngagementMessageRenderer is not { Id: { } id } notice)
        {
            return null;
        }

        string? link = notice.ActionButton?.ButtonRenderer?.NavigationEndpoint?.UrlEndpoint?.Url;
        return new EngagementItem
        {
            Id = id,
            Timestamp = Texts.ToTime(notice.TimestampUsec, now),
            MessageType = notice.Icon?.IconType switch
            {
                "POLL" => EngagementMessageType.PollResult,
                // Both notices of YouTube carry its logo; the help page they link to tells them apart.
                "YOUTUBE_ROUND" when Links(link, "subs_only_chat_viewer") =>
                    EngagementMessageType.SubscribersOnly,
                "YOUTUBE_ROUND" when Links(link, "2853856") =>
                    EngagementMessageType.CommunityGuidelines,
                _ => EngagementMessageType.Unknown,
            },
            Message = notice.Message.ToParts(),
            LearnMoreUrl = Texts.ToUri(link),
        };
    }

    /// <summary>The change of the chat's mode in a container; null when it holds something else.</summary>
    public static ChatModeChangeItem? ReadModeChange(
        ItemContainer? container,
        DateTimeOffset now
    ) =>
        container?.LiveChatModeChangeMessageRenderer is { Id: { } id } notice
            ? new ChatModeChangeItem
            {
                Id = id,
                Timestamp = Texts.ToTime(notice.TimestampUsec, now),
                // The icon does not depend on the language (observed 2026-11-17).
                Mode = notice.Icon?.IconType switch
                {
                    "TAB_SUBSCRIPTIONS" => ChatMode.SubscribersOnly,
                    "LIVE" => ChatMode.LiveCommentary,
                    "QUESTION_ANSWER" => ChatMode.Open,
                    _ => ChatMode.Unknown,
                },
                IconType = notice.Icon?.IconType,
                Text = notice.Text.ToParts(),
                Subtext = notice.Subtext.ToParts(),
            }
            : null;

    private static bool Links(string? link, string part) =>
        link?.Contains(part, StringComparison.Ordinal) == true;
}
