using System.Diagnostics.CodeAnalysis;
using YTLiveChat.Wire;

namespace YTLiveChat.Reading;

/// <summary>Reads what a watch page in English tells about a stream.</summary>
internal static class StreamDetailsReader
{
    /// <summary>Reads a page.</summary>
    /// <param name="page">The page's HTML.</param>
    /// <param name="requestedVideo">The video that was asked for, if it was one.</param>
    /// <returns>The details; null for a channel without a stream.</returns>
    /// <exception cref="LiveChatException">YouTube does not show the video.</exception>
    [SuppressMessage(
        "Maintainability",
        "CA1502:Avoid excessive complexity",
        Justification = "It fills one property after another; every value that may be missing counts as a branch."
    )]
    public static StreamDetails? Read(ReadOnlySpan<byte> page, string? requestedVideo)
    {
        if (WatchDocument.Read(page, requestedVideo) is not { } document)
        {
            return null;
        }

        VideoDetails? video = document.Player?.VideoDetails;
        PlayerMicroformatRenderer? about = document.Player?.Microformat?.PlayerMicroformatRenderer;
        PrimaryInfoRenderer? info = document.PrimaryInfo;
        ViewCountRenderer? views = info?.ViewCount?.VideoViewCountRenderer;
        LiveChatException? noChat = document.Chat?.Continuations is [_, ..]
            ? null
            : document.WhyNoChat(page);
        // A video that is private or gone has no title.
        string title = video?.Title
            ?? info?.Title.ToPlainText()
            ?? throw noChat
                ?? new LiveChatException(
                    LiveChatFailure.UnexpectedAnswer,
                    "The page has no title.",
                    document.VideoId
                );
        StreamStatus? status = StatusOf(about?.LiveBroadcastDetails, info);
        DateTimeOffset? start = about?.LiveBroadcastDetails?.StartTimestamp;
        return new StreamDetails
        {
            VideoId = document.VideoId,
            Title = title,
            Status = status,
            ChannelId = video?.ChannelId
                ?? document.Owner?.NavigationEndpoint?.BrowseEndpoint?.BrowseId,
            ChannelTitle = video?.Author ?? document.Owner?.Title.ToPlainText(),
            ChannelHandle = Texts.HandleIn(about?.OwnerProfileUrl),
            Description = video?.ShortDescription,
            Category = about?.Category,
            Tags = video?.Keywords ?? [],
            ThumbnailUrl = about?.Thumbnail.ToUrl() ?? video?.Thumbnail.ToUrl(),
            ScheduledAt = status == StreamStatus.Upcoming ? start : null,
            StartedAt = status == StreamStatus.Upcoming ? null : start,
            EndedAt = about?.LiveBroadcastDetails?.EndTimestamp,
            Duration = video?.LengthSeconds is > 0 and var seconds
                ? TimeSpan.FromSeconds(seconds)
                : null,
            ViewerCount = views?.IsLive == true ? views.OriginalViewCount : null,
            ViewCount = video?.ViewCount
                ?? (views?.IsLive == false ? views.OriginalViewCount : null),
            LikeCount = about?.LikeCount,
            IsMembersOnly = document.IsForMembers(page),
            IsUnlisted = about?.IsUnlisted == true,
            ChatFailure = noChat?.Failure,
        };
    }

    private static StreamStatus? StatusOf(BroadcastDetails? broadcast, PrimaryInfoRenderer? info) =>
        broadcast switch
        {
            { EndTimestamp: not null } => StreamStatus.Past,
            { IsLiveNow: true } => StreamStatus.Live,
            not null => StreamStatus.Upcoming,
            null when LiveState.IsBroadcasting(info) => StreamStatus.Live,
            null when info?.ViewCount?.VideoViewCountRenderer?.IsLive == true =>
                StreamStatus.Upcoming,
            _ => info?.DateText.ToPlainText()?.StartsWith("Streamed live", StringComparison.Ordinal)
            == true
                ? StreamStatus.Past
                : null,
        };
}
