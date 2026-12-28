using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using YTLiveChat.Wire;

namespace YTLiveChat.Reading;

/// <summary>
/// Reads the streams tab of a channel, requested in English and UTC. YouTube serves it in two forms: with
/// <c>lockupViewModel</c> entries (since 2026) and with <c>videoRenderer</c> ones.
/// </summary>
internal static class StreamsPageReader
{
    /// <summary>The streams in the tab's order, each once.</summary>
    /// <exception cref="LiveChatException">The page has no data.</exception>
    public static IReadOnlyList<StreamInfo> Read(ReadOnlySpan<byte> page)
    {
        List<StreamInfo> streams = [];
        HashSet<string> seen = [with(StringComparer.Ordinal)];
        Utf8JsonReader reader = PageContent.InitialDataReader(page);
        // The entries sit deep in the page's data, whose shape around them changes; the reader stops at each one.
        while (
            reader.Read()
            && !(reader.TokenType == JsonTokenType.EndObject && reader.CurrentDepth == 0)
        )
        {
            if (reader.TokenType != JsonTokenType.PropertyName)
            {
                continue;
            }

            StreamInfo? stream = null;
            if (reader.ValueTextEquals("lockupViewModel"u8))
            {
                stream = Read(Entry(ref reader, WireJson.Default.LockupViewModel));
            }
            else if (reader.ValueTextEquals("videoRenderer"u8))
            {
                stream = Read(Entry(ref reader, WireJson.Default.VideoRenderer));
            }

            if (stream is not null && seen.Add(stream.VideoId))
            {
                streams.Add(stream);
            }
        }

        return streams;
    }

    private static T? Entry<T>(ref Utf8JsonReader reader, JsonTypeInfo<T> type)
    {
        _ = reader.Read();
        return JsonSerializer.Deserialize(ref reader, type);
    }

    private static StreamInfo? Read(LockupViewModel? entry)
    {
        if (entry is not { ContentId: { } id, ContentType: null or "LOCKUP_CONTENT_TYPE_VIDEO" })
        {
            return null;
        }

        ThumbnailViewModel? picture = entry.ContentImage?.ThumbnailViewModel;
        ThumbnailBadgeViewModel? badge = picture
            ?.Overlays?.Select(static overlay =>
                overlay.ThumbnailBottomOverlayViewModel?.Badges is [var first, ..]
                    ? first.ThumbnailBadgeViewModel
                    : null
            )
            .FirstOrDefault(static found => found is not null);
        LockupMetadataViewModel? details = entry.Metadata?.LockupMetadataViewModel;
        List<string> lines = [.. ChannelPageReader.Parts(details?.Metadata)];
        TimeSpan? duration = ToDuration(badge?.Text);
        StreamStatus status = StatusOf(badge, duration);
        // "25,066 watching"; "584K views" and "Streamed 3 days ago", or for a stream for members only the latter; or
        // "Scheduled for 12/22/26, 1:00 AM"
        long? count = lines is [var first, ..] ? Numbers.EnglishCount(first) : null;
        return new StreamInfo
        {
            VideoId = id,
            Title = details?.Title?.Content ?? string.Empty,
            ThumbnailUrl = picture?.Image.ToUrl(),
            Status = status,
            ViewerCount = status == StreamStatus.Past ? null : count,
            ViewCount = status == StreamStatus.Past ? count : null,
            ScheduledAt =
                status == StreamStatus.Upcoming
                    ? lines.Select(ToStart).FirstOrDefault(static start => start is not null)
                    : null,
            PublishedTimeText =
                status == StreamStatus.Past
                && lines is [.., var last]
                && Numbers.EnglishCount(last) is null
                    ? last
                    : null,
            Duration = duration,
        };
    }

    // The badge on the picture tells the state without depending on the language: its style for a live stream, a
    // duration for one that is over, and any other text ("Upcoming") for a scheduled one.
    private static StreamStatus StatusOf(ThumbnailBadgeViewModel? badge, TimeSpan? duration) =>
        badge switch
        {
            { BadgeStyle: "THUMBNAIL_OVERLAY_BADGE_STYLE_LIVE" } => StreamStatus.Live,
            { Text: { } text } when duration is null && !string.IsNullOrWhiteSpace(text) =>
                StreamStatus.Upcoming,
            _ => StreamStatus.Past,
        };

    private static StreamInfo? Read(VideoRenderer? entry)
    {
        if (entry?.VideoId is not { } id)
        {
            return null;
        }

        string? style = entry
            .ThumbnailOverlays?.Select(static overlay =>
                overlay.ThumbnailOverlayTimeStatusRenderer?.Style
            )
            .FirstOrDefault(static found => found is not null);
        StreamStatus status = style switch
        {
            "LIVE" => StreamStatus.Live,
            "UPCOMING" => StreamStatus.Upcoming,
            _ when entry.UpcomingEventData is not null => StreamStatus.Upcoming,
            _ => StreamStatus.Past,
        };
        long? count = Numbers.EnglishCount(entry.ViewCountText.ToPlainText());
        return new StreamInfo
        {
            VideoId = id,
            Title = entry.Title.ToPlainText() ?? string.Empty,
            ThumbnailUrl = entry.Thumbnail.ToUrl(),
            Status = status,
            ViewerCount = status == StreamStatus.Past ? null : count,
            ViewCount = status == StreamStatus.Past ? count : null,
            ScheduledAt = entry.UpcomingEventData?.StartTime is { } start
                ? DateTimeOffset.FromUnixTimeSeconds(start)
                : null,
            PublishedTimeText = entry.PublishedTimeText.ToPlainText(),
            Duration = ToDuration(entry.LengthText.ToPlainText()),
        };
    }

    // "Scheduled for 12/22/26, 1:00 AM" or "Premieres 12/22/26, 1:00 AM", with a narrow no-break space before AM.
    private static DateTimeOffset? ToStart(string line) =>
        (line.After("Scheduled for ") ?? line.After("Premieres ")) is { } time
        && DateTimeOffset.TryParseExact(
            time.Replace('\u202f', ' ').Replace('\u00a0', ' '),
            "M/d/yy, h:mm tt",
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal,
            out DateTimeOffset start
        )
            ? start
            : null;

    // "12:34" or "1:23:45"; a long stream has more than 24 hours.
    private static TimeSpan? ToDuration(string? text)
    {
        string[] parts = text?.Split(':') ?? [];
        if (parts.Length is not (2 or 3))
        {
            return null;
        }

        int seconds = 0;
        foreach (string part in parts)
        {
            if (!int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out int value))
            {
                return null;
            }

            seconds = (seconds * 60) + value;
        }

        return TimeSpan.FromSeconds(seconds);
    }
}
