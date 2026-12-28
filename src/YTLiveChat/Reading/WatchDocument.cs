using YTLiveChat.Wire;

namespace YTLiveChat.Reading;

/// <summary>The data of a watch page.</summary>
/// <param name="VideoId">The video's id.</param>
/// <param name="Results">What is around the player.</param>
/// <param name="Player">The player; null when the page has none.</param>
internal sealed record WatchDocument(
    string VideoId,
    WatchNextResults? Results,
    PlayerResponse? Player
)
{
    /// <summary>Gets the chat, live or replayed.</summary>
    public PageChatRenderer? Chat => Results?.ConversationBar?.LiveChatRenderer;

    /// <summary>Gets the title, viewers and date under the player.</summary>
    public PrimaryInfoRenderer? PrimaryInfo =>
        Results
            ?.Results?.Results?.Contents?.Select(static part => part.VideoPrimaryInfoRenderer)
            .FirstOrDefault(static info => info is not null);

    /// <summary>Gets the channel under the player.</summary>
    public OwnerRenderer? Owner =>
        Results
            ?.Results?.Results?.Contents?.Select(static part =>
                part.VideoSecondaryInfoRenderer?.Owner?.VideoOwnerRenderer
            )
            .FirstOrDefault(static owner => owner is not null);

    /// <summary>Reads a page.</summary>
    /// <param name="page">The page's HTML.</param>
    /// <param name="requestedVideo">The video that was asked for, if it was one.</param>
    /// <returns>The data; null for the page of a channel, which one without a stream answers with.</returns>
    /// <exception cref="LiveChatException">The page has no data.</exception>
    public static WatchDocument? Read(ReadOnlySpan<byte> page, string? requestedVideo)
    {
        WatchPageData data = PageContent.InitialData(page, WireJson.Default.WatchPageData);
        // Every watch page names its video here.
        string? video = data.CurrentVideoEndpoint?.WatchEndpoint?.VideoId ?? requestedVideo;
        return video is null
            ? null
            : new WatchDocument(
                video,
                data.Contents?.TwoColumnWatchNextResults,
                PageContent.Player(page)
            );
    }

    /// <summary>Whether only members of the channel can watch.</summary>
    /// <param name="page">The page's HTML.</param>
    /// <returns>True for a video for members.</returns>
    public bool IsForMembers(ReadOnlySpan<byte> page) =>
        // The badge beside the title, as recommended videos have badges of their own, or the player's offer to join.
        PrimaryInfo?.Badges?.Any(static badge =>
            badge.MetadataBadgeRenderer?.Style == "BADGE_STYLE_TYPE_MEMBERS_ONLY"
        ) == true
        || page.IndexOf("playerLegacyDesktopYpcOfferRenderer"u8) >= 0;

    /// <summary>Why the page has no chat that can be read.</summary>
    /// <param name="page">The page's HTML.</param>
    /// <returns>The reason.</returns>
    public LiveChatException WhyNoChat(ReadOnlySpan<byte> page)
    {
        LiveChatFailure failure = FailureOf(page);
        return new LiveChatException(failure, Describe(failure), VideoId);
    }

    private static string Describe(LiveChatFailure failure) =>
        failure switch
        {
            LiveChatFailure.MembersOnly => "The stream is for members of the channel.",
            LiveChatFailure.ChatDisabled => "The chat is turned off for this stream.",
            LiveChatFailure.SignInRequired => "YouTube asks for a sign-in to show this stream.",
            LiveChatFailure.Unplayable => "YouTube does not play this stream here.",
            LiveChatFailure.VideoUnavailable =>
                "The video does not exist, is private or was removed.",
            LiveChatFailure.StreamEnded => "The stream is over.",
            _ => "The video is not a live stream.",
        };

    // YouTube's sign-in check hides the player alone. The date below it still tells an upload ("Apr 24, 2005") and a
    // stream that is over ("Streamed live on ...") from one that a sign-in would show.
    private static LiveChatFailure BehindSignIn(string? date) =>
        date switch
        {
            null => LiveChatFailure.SignInRequired,
            _ when date.StartsWith("Streamed", StringComparison.Ordinal)
                    || date.StartsWith("Premiered", StringComparison.Ordinal) =>
                LiveChatFailure.StreamEnded,
            _ when date.StartsWith("Started", StringComparison.Ordinal)
                    || date.StartsWith("Scheduled", StringComparison.Ordinal)
                    || date.StartsWith("Premiere", StringComparison.Ordinal) =>
                LiveChatFailure.SignInRequired,
            _ => LiveChatFailure.NoStream,
        };

    private LiveChatFailure FailureOf(ReadOnlySpan<byte> page)
    {
        string? status = Player?.PlayabilityStatus?.Status;
        // Where a chat would be, a live stream with its chat turned off says so ("Chat is disabled for this live
        // stream."). A stream for members says the same and is caught first; behind YouTube's sign-in check only the
        // player is refused, and signing in would bring no chat.
        return status switch
        {
            "UNPLAYABLE" => IsForMembers(page)
                ? LiveChatFailure.MembersOnly
                : LiveChatFailure.Unplayable,
            "ERROR" => LiveChatFailure.VideoUnavailable,
            _ when Results?.ConversationBar?.ConversationBarRenderer?.AvailabilityMessage
                    is not null => LiveChatFailure.ChatDisabled,
            "LOGIN_REQUIRED" => BehindSignIn(PrimaryInfo?.DateText.ToPlainText()),
            _ when Player
                    ?.Microformat
                    ?.PlayerMicroformatRenderer
                    ?.LiveBroadcastDetails
                    ?.EndTimestamp
                    is not null => LiveChatFailure.StreamEnded,
            _ => LiveChatFailure.NoStream,
        };
    }
}
