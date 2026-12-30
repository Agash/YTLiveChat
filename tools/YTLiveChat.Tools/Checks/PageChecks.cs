using System.Diagnostics.CodeAnalysis;
using YTLiveChat.Reading;
using YTLiveChat.Tools.Commands;
using static YTLiveChat.Tools.Checks.CheckFailedException;

namespace YTLiveChat.Tools.Checks;

/// <summary>Checks what is read from pages, without following a chat.</summary>
[SuppressMessage("Usage", "MA0076", Justification = "The program runs with the invariant culture.")]
internal sealed class PageChecks(YTLiveChatClient client, Channels channels)
{
    public IEnumerable<Check> All =>
        [
            new("Streams tabs", StreamsTabsAsync),
            new("Details of a live stream", LiveAsync),
            new("Details of a scheduled stream", ScheduledAsync),
            new("Details of a past stream", PastAsync),
            new("Details of an uploaded video", UploadAsync),
            new("Details of a stream for members", ForMembersAsync),
            new("Details of a video that does not exist", MissingAsync),
            new("Metadata in one request", MetadataAsync),
            new("Channel profiles", ProfilesAsync),
        ];

    private static LiveChatSource VideoOf(ChannelStream stream) =>
        LiveChatSource.FromVideoId(stream.Stream.VideoId);

    private async Task<string> StreamsTabsAsync(CancellationToken cancellationToken)
    {
        await channels.ReadAsync(cancellationToken).ConfigureAwait(false);
        int found = channels.Streams.Select(static s => s.Channel).Distinct().Count();
        int Count(StreamStatus status) => channels.Streams.Count(s => s.Stream.Status == status);
        Expect(
            found > channels.Sources.Count * 0.7,
            $"only {found} of {channels.Sources.Count} channels had streams"
        );
        ChannelStream[] incomplete =
        [
            .. channels.Streams.Where(static s =>
                s.Stream
                    is { Title: "" }
                        or { ThumbnailUrl: null }
                        or { Status: StreamStatus.Upcoming, ScheduledAt: null }
                        or { Status: StreamStatus.Past, Duration: null }
                        or { Status: StreamStatus.Past, PublishedTimeText: null }
            ),
        ];
        Expect(
            incomplete.Length == 0,
            $"{incomplete.Length} incomplete, such as {incomplete.FirstOrDefault()?.Stream}"
        );
        return $"{found} channels: {Count(StreamStatus.Live)} live, {Count(StreamStatus.Upcoming)} scheduled, "
            + $"{Count(StreamStatus.Past)} past";
    }

    private async Task<string> LiveAsync(CancellationToken cancellationToken)
    {
        ChannelStream live = channels.One(static s => s.Stream.Status == StreamStatus.Live);
        StreamDetails details = await DetailsAsync(live.Channel, cancellationToken)
            .ConfigureAwait(false);
        Expect(
            details is { Status: StreamStatus.Live, ViewerCount: > 0, ScheduledAt: null },
            $"{details}"
        );
        Expect(details.ChannelId is not null && details.ChannelTitle is not null, "no channel");
        return Samples.Describe(details) + $", since {details.StartedAt?.ToString("u") ?? "-"}";
    }

    private async Task<string> ScheduledAsync(CancellationToken cancellationToken)
    {
        DateTimeOffset later = TimeProvider.System.GetUtcNow().AddMinutes(10);
        ChannelStream waiting = channels.One(s => s.Stream.ScheduledAt > later);
        StreamDetails details = await DetailsAsync(VideoOf(waiting), cancellationToken)
            .ConfigureAwait(false);
        Expect(details is { Status: StreamStatus.Upcoming, StartedAt: null }, $"{details}");
        // The tab gives the start to the minute.
        Expect(
            (details.ScheduledAt - waiting.Stream.ScheduledAt)?.Duration() is not { } apart
                || apart < TimeSpan.FromMinutes(1),
            $"starts {details.ScheduledAt:u}, the tab says {waiting.Stream.ScheduledAt:u}"
        );
        return Samples.Describe(details) + $", starts {details.ScheduledAt?.ToString("u") ?? "-"}";
    }

    private async Task<string> PastAsync(CancellationToken cancellationToken)
    {
        StreamDetails details = await DetailsAsync(
                LiveChatSource.FromVideoId(Samples.Past),
                cancellationToken
            )
            .ConfigureAwait(false);
        Expect(
            details is { Status: StreamStatus.Past, ViewerCount: null, ViewCount: > 0 },
            $"{details}"
        );
        return Samples.Describe(details)
            + $", {details.StartedAt:u} to {details.EndedAt:u}, {details.Duration}";
    }

    private async Task<string> UploadAsync(CancellationToken cancellationToken)
    {
        StreamDetails details = await DetailsAsync(
                LiveChatSource.FromVideoId(Samples.Upload),
                cancellationToken
            )
            .ConfigureAwait(false);
        Expect(details is { Status: null, ChatFailure: not null, ViewCount: > 0 }, $"{details}");
        return Samples.Describe(details) + $", chat: {details.ChatFailure}";
    }

    private async Task<string> ForMembersAsync(CancellationToken cancellationToken)
    {
        // YouTube shows no views for most of them on the tab.
        ChannelStream[] candidates =
        [
            .. channels
                .Streams.Where(static s =>
                    s.Stream is { Status: StreamStatus.Past, ViewCount: null }
                )
                .Take(8),
        ];
        foreach (ChannelStream candidate in candidates)
        {
            StreamDetails details = await DetailsAsync(VideoOf(candidate), cancellationToken)
                .ConfigureAwait(false);
            if (details.IsMembersOnly)
            {
                Expect(
                    details.ChatFailure == LiveChatFailure.MembersOnly,
                    $"chat: {details.ChatFailure}"
                );
                return Samples.Describe(details);
            }
        }

        throw new CheckFailedException($"none of {candidates.Length} candidates says so");
    }

    private async Task<string> MissingAsync(CancellationToken cancellationToken)
    {
        try
        {
            StreamDetails details = await DetailsAsync(
                    LiveChatSource.FromVideoId(Samples.Missing),
                    cancellationToken
                )
                .ConfigureAwait(false);
            throw new CheckFailedException($"{details}");
        }
        catch (LiveChatException exception)
        {
            Expect(exception.Failure == LiveChatFailure.VideoUnavailable, $"{exception.Failure}");
            return exception.Message;
        }
    }

    private async Task<string> MetadataAsync(CancellationToken cancellationToken)
    {
        StreamMetadataItem live = await client
            .GetStreamMetadataAsync(Samples.Endless, cancellationToken)
            .ConfigureAwait(false);
        Expect(
            live is { IsLive: true, ViewerCount: > 0, Title: not null }
                && LiveState.IsBroadcasting(live),
            $"{live}"
        );
        StreamMetadataItem past = await client
            .GetStreamMetadataAsync(Samples.Past, cancellationToken)
            .ConfigureAwait(false);
        Expect(
            past is { ViewerCount: null, ViewCount: > 0 } && !LiveState.IsBroadcasting(past),
            $"{past}"
        );
        return $"live: {Samples.Show(live.ViewerCount)} viewers, likes {Samples.Show(live.LikeCount)}, {live.DateText}; "
            + $"past: {Samples.Show(past.ViewCount)} views, likes {Samples.Show(past.LikeCount)}, {past.DateText}";
    }

    private async Task<string> ProfilesAsync(CancellationToken cancellationToken)
    {
        ChannelInfo? with = await client
            .GetChannelInfoAsync(LiveChatSource.FromHandle("HakosBaelz"), cancellationToken)
            .ConfigureAwait(false);
        Expect(
            with
                is {
                    HasMemberships: true,
                    SubscriberCount: > 0,
                    VideoCount: > 0,
                    AvatarUrl: not null,
                    BannerUrl: not null,
                    Description: not null,
                },
            $"{with}"
        );
        // The same channel by its id, and one without memberships.
        ChannelInfo? byId = await client
            .GetChannelInfoAsync(LiveChatSource.FromChannelId(with.ChannelId), cancellationToken)
            .ConfigureAwait(false);
        Expect(byId?.Handle == "@HakosBaelz", $"{byId}");
        ChannelInfo? without = await client
            .GetChannelInfoAsync(LiveChatSource.FromHandle("NASA"), cancellationToken)
            .ConfigureAwait(false);
        Expect(
            without is { HasMemberships: false, SubscriberCount: > 0, IsVerified: true },
            $"{without}"
        );
        ChannelInfo? missing = await client
            .GetChannelInfoAsync(
                LiveChatSource.FromHandle("this-channel-does-not-exist-4711"),
                cancellationToken
            )
            .ConfigureAwait(false);
        Expect(missing is null, $"{missing}");
        return $"{with.Title}: {Samples.Show(with.SubscriberCount)}, {without.Title}: "
            + $"{Samples.Show(without.SubscriberCount)} subscribers";
    }

    private async Task<StreamDetails> DetailsAsync(
        LiveChatSource source,
        CancellationToken cancellationToken
    ) =>
        await client.GetStreamDetailsAsync(source, cancellationToken).ConfigureAwait(false)
        ?? throw new CheckFailedException($"{source} has no stream");
}
