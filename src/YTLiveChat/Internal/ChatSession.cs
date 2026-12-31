using System.Diagnostics.CodeAnalysis;
using YTLiveChat.Events;
using YTLiveChat.Reading;

namespace YTLiveChat.Internal;

/// <summary>One connection to a chat, from <see cref="IYTLiveChatClient.Start"/> to its end.</summary>
internal sealed class ChatSession(LiveChatSource source, SessionContext session)
{
    private readonly LiveStreamFinder _finder = new(source, session);

    // The stream announced as live and not yet as ended.
    private string? _live;
    private Exception? _reported;

    /// <summary>Reads until the chat is over, fails for good or is cancelled, and tells which.</summary>
    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "Runs in the background, where nobody could catch it; the events carry it instead."
    )]
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        session.Logger.SessionStarted(source);
        ChatStopReason reason = ChatStopReason.StreamEnded;
        Exception? error = null;
        try
        {
            await ReadAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
            // Deliberately not logged: whatever fails while the chat is being stopped fails because of that.
            reason = ChatStopReason.Stopped;
        }
        catch (Exception exception)
        {
            reason = ChatStopReason.Failed;
            error = exception;
            End(LivestreamEndReason.ChatFailed);
            if (_reported != exception)
            {
                session.Emit(new ErrorOccurredEventArgs { Error = exception });
            }
        }

        session.Logger.SessionStopped(error, source, reason);
        session.Emit(new ChatStoppedEventArgs { Reason = reason, Error = error });
    }

    private async Task ReadAsync(CancellationToken cancellationToken)
    {
        string? reading = null;
        ChatActionReader? actions = null;
        while (true)
        {
            WatchPage page = await FindAsync(cancellationToken).ConfigureAwait(false);
            session.Logger.ChatFound(page.VideoId, page.IsBroadcasting);
            if (page.VideoId != _live)
            {
                End(LivestreamEndReason.AnotherStreamStarted);
            }

            // A chat opened again after a failure goes on where it was, without repeating what was already told.
            if (actions is null || page.VideoId != reading)
            {
                reading = page.VideoId;
                actions = new ChatActionReader(page.VideoId, session);
                session.Emit(
                    new InitialPageLoadedEventArgs
                    {
                        VideoId = page.VideoId,
                        ChannelId = page.ChannelId,
                    }
                );
            }
            else
            {
                session.Emit(new ChatRecoveredEventArgs { VideoId = page.VideoId });
            }

            if (page.IsBroadcasting && _live is null)
            {
                _live = page.VideoId;
                session.Emit(
                    new LivestreamStartedEventArgs
                    {
                        VideoId = page.VideoId,
                        ChannelId = page.ChannelId,
                        StartedAt = page.StartedAt,
                    }
                );
            }

            LiveChatReader reader = new(page, actions, _finder, session);
            try
            {
                LivestreamEndReason reason = await reader
                    .RunAsync(cancellationToken)
                    .ConfigureAwait(false);
                _live = reader.IsBroadcasting ? page.VideoId : null;
                End(reason);
                actions = null;
                if (!_finder.Follows)
                {
                    return;
                }

                // Right after its end a stream can still be the channel's current one.
                if (reason == LivestreamEndReason.ChatClosed)
                {
                    await session
                        .DelayAsync(session.Options.LiveCheckInterval, cancellationToken)
                        .ConfigureAwait(false);
                }
            }
            catch (Exception exception)
                when (RequestBackoff.IsPassing(exception, cancellationToken))
            {
                _live = reader.IsBroadcasting ? page.VideoId : null;
                _reported = exception;
                if (!_finder.Follows)
                {
                    throw;
                }

                session.Logger.Reopening(exception, page.VideoId);
            }
        }
    }

    // Following a channel goes on for days: a stream that is not there yet, a lost connection or a limited address only
    // delays it.
    private async Task<WatchPage> FindAsync(CancellationToken cancellationToken)
    {
        bool isWaiting = false;
        int failures = 0;
        while (true)
        {
            TimeSpan pause = session.Options.LiveCheckInterval;
            try
            {
                return await _finder.FindAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception)
                when (_finder.Follows && RequestBackoff.IsPassing(exception, cancellationToken))
            {
                failures++;
                TimeSpan backoff = RequestBackoff.DelayFor(
                    failures,
                    exception,
                    session.Time.GetUtcNow()
                );
                pause = backoff > pause ? backoff : pause;
                session.Logger.SearchFailed(exception, source, failures, pause);
                session.Emit(new ErrorOccurredEventArgs { Error = exception });
            }
            catch (LiveChatException exception)
                when (_finder.Follows && exception.Failure != LiveChatFailure.ChannelNotFound)
            {
                failures = 0;
                End(LivestreamEndReason.ChatClosed);
                if (!isWaiting)
                {
                    isWaiting = true;
                    session.Logger.Waiting(source, exception.Message);
                    session.Emit(new WaitingForLivestreamEventArgs { Source = source });
                }
            }

            await session.DelayAsync(pause, cancellationToken).ConfigureAwait(false);
        }
    }

    private void End(LivestreamEndReason reason)
    {
        if (_live is { } ended)
        {
            _live = null;
            session.Emit(new LivestreamEndedEventArgs { VideoId = ended, Reason = reason });
        }
    }
}
