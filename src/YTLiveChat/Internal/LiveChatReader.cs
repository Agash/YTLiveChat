using YTLiveChat.Events;
using YTLiveChat.Reading;
using YTLiveChat.Wire;

namespace YTLiveChat.Internal;

/// <summary>Reads the chat of one stream until it closes.</summary>
internal sealed class LiveChatReader(
    WatchPage page,
    ChatActionReader actions,
    LiveStreamFinder finder,
    SessionContext session
)
{
    private const int MaxFailures = 5;

    private DateTimeOffset _nextLiveCheck =
        session.Time.GetUtcNow() + session.Options.LiveCheckInterval;

    /// <summary>Gets a value indicating whether the stream is live, as opposed to waiting to start.</summary>
    public bool IsBroadcasting { get; private set; } = page.IsBroadcasting;

    /// <summary>Reads until the chat closes or the channel goes live with another stream.</summary>
    /// <returns>Which of the two happened.</returns>
    /// <exception cref="Exception">The last of several requests that failed in a row.</exception>
    public async Task<LivestreamEndReason> RunAsync(CancellationToken cancellationToken)
    {
        using var beside = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task metadata = new StreamMetadataReader(page, session).RunAsync(beside.Token);
        try
        {
            return await ReadAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            await beside.CancelAsync().ConfigureAwait(false);
            await metadata.ConfigureAwait(false);
        }
    }

    private async Task<LivestreamEndReason> ReadAsync(CancellationToken cancellationToken)
    {
        RawActionLog log = new(session);
        string continuation = page.Continuation;
        bool choosesView = session.Options.ChatView == ChatView.AllMessages;
        TimeSpan wait = session.Options.RequestInterval;
        int failures = 0;
        while (true)
        {
            TimeSpan pause;
            try
            {
                ChatResponse response = await session
                    .Innertube.GetChatAsync(page.Settings, continuation, cancellationToken)
                    .ConfigureAwait(false);
                ChatContinuation? chat = response.ContinuationContents?.LiveChatContinuation;
                // Before anything is reported, so the top chat's messages do not come twice.
                if (choosesView && ChatViews.AllMessages(chat) is { } allMessages)
                {
                    session.Logger.ReadsAllMessages(page.VideoId);
                    continuation = allMessages;
                    choosesView = false;
                    continue;
                }

                choosesView = false;
                await log.WriteAsync(chat?.Actions, cancellationToken).ConfigureAwait(false);
                actions.Read(response);
                if (failures > 0)
                {
                    failures = 0;
                    session.Emit(new ChatRecoveredEventArgs { VideoId = page.VideoId });
                }

                if (ChatViews.Next(chat) is not { Continuation: { Length: > 0 } token } next)
                {
                    return LivestreamEndReason.ChatClosed;
                }

                continuation = token;
                if (await HasAnotherStreamStartedAsync(cancellationToken).ConfigureAwait(false))
                {
                    return LivestreamEndReason.AnotherStreamStarted;
                }

                wait = PollPace.Next(
                    wait,
                    chat?.Actions is { Count: > 0 },
                    TimeSpan.FromMilliseconds(next.TimeoutMs),
                    session.Options
                );
                pause = wait;
            }
            catch (Exception exception)
                when (RequestBackoff.IsPassing(exception, cancellationToken))
            {
                session.Emit(new ErrorOccurredEventArgs { Error = exception });
                failures++;
                if (failures > MaxFailures)
                {
                    throw;
                }

                pause = RequestBackoff.DelayFor(failures, exception, session.Time.GetUtcNow());
                session.Logger.ReadFailed(exception, page.VideoId, failures, pause);
            }

            await session.DelayAsync(pause, cancellationToken).ConfigureAwait(false);
        }
    }

    // A waiting room's chat is open before the stream starts. A channel with a permanent one goes live with another
    // stream, which is then the one to read.
    private async Task<bool> HasAnotherStreamStartedAsync(CancellationToken cancellationToken)
    {
        DateTimeOffset now = session.Time.GetUtcNow();
        if (IsBroadcasting || now < _nextLiveCheck)
        {
            return false;
        }

        _nextLiveCheck = now + session.Options.LiveCheckInterval;
        try
        {
            (bool isLive, DateTimeOffset? startedAt) = await ReadLiveStateAsync(cancellationToken)
                .ConfigureAwait(false);
            if (!isLive)
            {
                return await finder
                    .HasOtherLiveStreamAsync(page.VideoId, cancellationToken)
                    .ConfigureAwait(false);
            }

            IsBroadcasting = true;
            session.Emit(
                new LivestreamStartedEventArgs
                {
                    VideoId = page.VideoId,
                    ChannelId = page.ChannelId,
                    StartedAt = startedAt,
                }
            );
        }
        catch (Exception exception) when (RequestBackoff.IsPassing(exception, cancellationToken))
        {
            session.Logger.LiveStateUnreadable(exception, page.VideoId);
        }

        return false;
    }

    // The player is refused to addresses of data centers once the stream is live; its metadata is not.
    private async Task<(bool IsLive, DateTimeOffset? StartedAt)> ReadLiveStateAsync(
        CancellationToken cancellationToken
    )
    {
        PlayerResponse player = await session
            .Innertube.GetPlayerAsync(page.Settings, page.VideoId, cancellationToken)
            .ConfigureAwait(false);
        if (LiveState.IsBroadcasting(player) is { } isLive)
        {
            return (isLive, LiveState.StartedAt(player));
        }

        MetadataResponse metadata = await session
            .Innertube.GetMetadataAsync(
                page.Settings,
                page.VideoId,
                continuation: null,
                cancellationToken
            )
            .ConfigureAwait(false);
        return (
            LiveState.IsBroadcasting(EntityReader.ReadMetadata(metadata, page.VideoId)),
            StartedAt: null
        );
    }
}
