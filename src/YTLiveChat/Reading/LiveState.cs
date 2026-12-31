using YTLiveChat.Wire;

namespace YTLiveChat.Reading;

/// <summary>Tells whether a stream is live.</summary>
internal static class LiveState
{
    /// <summary>
    /// Whether the player shows the stream live; null when it does not tell. Observed 2026-11-17: a live stream has
    /// <c>isLiveNow</c>; a waiting room has it false and <c>isUpcoming</c>, one that ended false and an end. To
    /// addresses of data centers YouTube answers with its sign-in check instead, which tells nothing.
    /// </summary>
    public static bool? IsBroadcasting(PlayerResponse? player) =>
        player?.Microformat?.PlayerMicroformatRenderer?.LiveBroadcastDetails?.IsLiveNow
        ?? (player?.VideoDetails is { } video ? video.IsLive && !video.IsUpcoming : null);

    /// <summary>When the stream the player shows live went live; null when it is not live or the player does not tell.</summary>
    public static DateTimeOffset? StartedAt(PlayerResponse? player) =>
        player?.Microformat?.PlayerMicroformatRenderer?.LiveBroadcastDetails
            is { IsLiveNow: true } live
            ? live.StartTimestamp
            : null;

    /// <summary>
    /// Whether a watch page shows the stream live; behind the sign-in check it has nothing else that tells.
    /// </summary>
    public static bool IsBroadcasting(PrimaryInfoRenderer? page) =>
        IsBroadcasting(
            page?.ViewCount?.VideoViewCountRenderer?.IsLive,
            page?.DateText.ToPlainText()
        );

    /// <summary>Whether the metadata shows the stream live.</summary>
    public static bool IsBroadcasting(StreamMetadataItem metadata) =>
        IsBroadcasting(metadata.IsLive, metadata.DateText);

    // A waiting room counts viewers too, so the date line decides: "Started streaming ..." while live, "Scheduled for
    // ..." before and "Streamed live ..." after. A premiere says "Premiere in progress ..." and "Premieres ...".
    private static bool IsBroadcasting(bool? countsViewers, string? date) =>
        countsViewers == true
        && date is not null
        && !date.StartsWith("Scheduled", StringComparison.Ordinal)
        && !date.StartsWith("Premieres", StringComparison.Ordinal);
}
