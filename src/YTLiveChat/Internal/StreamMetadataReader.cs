using YTLiveChat.Events;
using YTLiveChat.Reading;
using YTLiveChat.Wire;

namespace YTLiveChat.Internal;

/// <summary>Reads what the watch page shows around a stream, at the pace YouTube names, while someone listens.</summary>
internal sealed class StreamMetadataReader(WatchPage page, SessionContext session)
{
    private static readonly TimeSpan _shortestWait = TimeSpan.FromSeconds(5);

    /// <summary>Reads until it is cancelled.</summary>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        string? continuation = null;
        TimeSpan wait = _shortestWait;
        try
        {
            while (true)
            {
                if (session.WantsMetadata())
                {
                    (continuation, wait) = await ReadAsync(continuation, wait, cancellationToken)
                        .ConfigureAwait(false);
                }

                await session.DelayAsync(wait, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Deliberately not logged: the chat is no longer read, and this ends with it.
        }
    }

    private async Task<(string? Continuation, TimeSpan Wait)> ReadAsync(
        string? continuation,
        TimeSpan wait,
        CancellationToken cancellationToken
    )
    {
        try
        {
            MetadataResponse response = await session
                .Innertube.GetMetadataAsync(
                    page.Settings,
                    page.VideoId,
                    continuation,
                    cancellationToken
                )
                .ConfigureAwait(false);
            session.Emit(
                new StreamMetadataUpdatedEventArgs
                {
                    Metadata = EntityReader.ReadMetadata(response, page.VideoId),
                }
            );
            ContinuationData? next = response.Continuation?.TimedContinuationData;
            var named = TimeSpan.FromMilliseconds(next?.TimeoutMs ?? 0);
            return (
                next?.Continuation ?? continuation,
                named > _shortestWait ? named : _shortestWait
            );
        }
        catch (Exception exception) when (RequestBackoff.IsPassing(exception, cancellationToken))
        {
            session.Logger.MetadataUnreadable(exception, page.VideoId);
            return (continuation, wait);
        }
    }
}
