using System.Text.Json;
using YTLiveChat.Events;
using YTLiveChat.Reading;

namespace YTLiveChat.Internal;

/// <summary>Finds the stream of a source whose chat is to be read.</summary>
internal sealed class LiveStreamFinder(LiveChatSource source, SessionContext session)
{
    private static readonly TimeSpan _shortestSetAside = TimeSpan.FromMinutes(5);

    // Streams whose chat could not be opened, such as those for members, and until when they are passed over.
    private readonly Dictionary<string, DateTimeOffset> _setAside = [with(StringComparer.Ordinal)];
    private string? _lastInaccessible;

    // The stream whose page was read last.
    private string? _opened;

    /// <summary>Gets a value indicating whether the source is a channel that is followed from stream to stream.</summary>
    public bool Follows { get; } = source.IsChannel && session.Options.FollowChannel;

    /// <summary>Opens the stream to read: the live one, otherwise the next scheduled one.</summary>
    /// <exception cref="LiveChatException">There is none, or its chat cannot be read.</exception>
    public async Task<WatchPage> FindAsync(CancellationToken cancellationToken)
    {
        if (!source.IsChannel)
        {
            return await OpenAsync(source, cancellationToken).ConfigureAwait(false);
        }

        string? picked = await PickAsync(session.Options.OnlyBroadcastingStreams, cancellationToken)
            .ConfigureAwait(false);
        if (picked is not null)
        {
            return await OpenAsync(LiveChatSource.FromVideoId(picked), cancellationToken)
                .ConfigureAwait(false);
        }

        // The streams tab can lag behind or leave a stream out; the channel's live page leads to the current one.
        WatchPage page = await OpenAsync(source, cancellationToken).ConfigureAwait(false);
        return
            IsPassedOver(page.VideoId)
            || (session.Options.OnlyBroadcastingStreams && !page.IsBroadcasting)
            ? throw new LiveChatException(
                LiveChatFailure.NoStream,
                "The channel's current stream is one that is passed over.",
                page.VideoId
            )
            : page;
    }

    /// <summary>Whether the followed channel is live with another stream than the one given.</summary>
    public async Task<bool> HasOtherLiveStreamAsync(
        string videoId,
        CancellationToken cancellationToken
    ) =>
        Follows
        && await PickAsync(onlyLive: true, cancellationToken).ConfigureAwait(false) is { } live
        && live != videoId;

    private static bool IsInaccessible(LiveChatFailure failure) =>
        failure
            is LiveChatFailure.MembersOnly
                or LiveChatFailure.SignInRequired
                or LiveChatFailure.ChatDisabled
                or LiveChatFailure.Unplayable
                or LiveChatFailure.VideoUnavailable;

    private async Task<WatchPage> OpenAsync(
        LiveChatSource target,
        CancellationToken cancellationToken
    )
    {
        byte[] html = await session
            .Innertube.GetWatchPageAsync(target, cancellationToken)
            .ConfigureAwait(false)
            ?? throw (
                target.IsChannel
                    ? new LiveChatException(
                        LiveChatFailure.ChannelNotFound,
                        $"There is no channel '{target}'."
                    )
                    : new LiveChatException(
                        LiveChatFailure.VideoUnavailable,
                        "The video does not exist.",
                        target.VideoId
                    )
            );
        try
        {
            var page = WatchPage.Read(html, target.VideoId);
            _opened = page.VideoId;
            return page.IsReplay
                ? throw new LiveChatException(
                    LiveChatFailure.StreamEnded,
                    "The stream is over.",
                    page.VideoId
                )
                : page;
        }
        catch (LiveChatException exception) when (Follows && IsInaccessible(exception.Failure))
        {
            SetAside(exception);
            throw;
        }
    }

    // The live stream, or the scheduled one that starts next; null when the tab has neither or cannot be read.
    private async Task<string?> PickAsync(bool onlyLive, CancellationToken cancellationToken)
    {
        try
        {
            byte[]? html = await session
                .Innertube.GetStreamsPageAsync(source, cancellationToken)
                .ConfigureAwait(false);
            if (html is null)
            {
                return null;
            }

            StreamInfo[] streams =
            [
                .. StreamsPageReader.Read(html).Where(stream => !IsPassedOver(stream.VideoId)),
            ];
            // A channel can be live with several at once, whose order in the tab changes; the one being read stays.
            StreamInfo? picked = streams
                .Where(static stream => stream.Status == StreamStatus.Live)
                .OrderByDescending(stream => stream.VideoId == _opened)
                .FirstOrDefault();
            if (picked is null && !onlyLive)
            {
                picked = streams
                    .Where(static stream => stream.Status == StreamStatus.Upcoming)
                    .OrderBy(static stream => stream.ScheduledAt ?? DateTimeOffset.MaxValue)
                    .FirstOrDefault();
            }

            return picked?.VideoId;
        }
        catch (Exception exception)
            when (exception
                    is JsonException
                        or LiveChatException { Failure: LiveChatFailure.UnexpectedAnswer }
            )
        {
            session.Logger.StreamsUnreadable(exception, source);
            return null;
        }
    }

    private bool IsPassedOver(string videoId) =>
        session.Options.IgnoredVideoIds.Contains(videoId, StringComparer.Ordinal)
        || (
            _setAside.TryGetValue(videoId, out DateTimeOffset until)
            && session.Time.GetUtcNow() < until
        );

    private void SetAside(LiveChatException exception)
    {
        if (exception.VideoId is not { } videoId)
        {
            return;
        }

        TimeSpan checks = session.Options.LiveCheckInterval * 5;
        _setAside[videoId] =
            session.Time.GetUtcNow() + (checks > _shortestSetAside ? checks : _shortestSetAside);
        if (videoId == _lastInaccessible)
        {
            return;
        }

        _lastInaccessible = videoId;
        session.Logger.Inaccessible(videoId, exception.Failure);
        session.Emit(
            new LivestreamInaccessibleEventArgs { VideoId = videoId, Failure = exception.Failure }
        );
    }
}
