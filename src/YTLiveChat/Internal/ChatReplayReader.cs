using System.Runtime.CompilerServices;
using System.Text.Json;
using YTLiveChat.Reading;
using YTLiveChat.Wire;

namespace YTLiveChat.Internal;

/// <summary>Reads the chat of a stream that is over.</summary>
internal sealed class ChatReplayReader(
    InnertubeClient innertube,
    YTLiveChatOptions options,
    TimeProvider time
)
{
    /// <summary>Reads the entries in the order of the video.</summary>
    public async IAsyncEnumerable<ReplayChatItem> ReadAsync(
        string videoId,
        TimeSpan from,
        [EnumeratorCancellation] CancellationToken cancellationToken
    )
    {
        byte[] html = await innertube
            .GetWatchPageAsync(LiveChatSource.FromVideoId(videoId), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new LiveChatException(
                LiveChatFailure.VideoUnavailable,
                "The video does not exist.",
                videoId
            );
        var page = WatchPage.Read(html, videoId);
        if (!page.IsReplay)
        {
            throw new LiveChatException(
                LiveChatFailure.NoReplay,
                "The stream is not over yet.",
                videoId
            );
        }

        // Only the token of the watch page opens the replay page, and only its header has the ones of the two views.
        byte[]? replay = await innertube
            .GetReplayPageAsync(page.Continuation, cancellationToken)
            .ConfigureAwait(false);
        ChatContinuation? chat = PageContent
            .InitialData(replay, WireJson.Default.ChatResponse)
            ?.ContinuationContents?.LiveChatContinuation
            ?? throw new LiveChatException(
                LiveChatFailure.UnexpectedAnswer,
                "YouTube's replay page has no chat.",
                videoId
            );
        TimeSpan offset = from;
        string? continuation =
            options.ChatView == ChatView.AllMessages ? ChatViews.AllMessages(chat) : null;
        if (continuation is null)
        {
            foreach (ReplayChatItem item in EntriesOf(chat, from))
            {
                yield return item;
            }

            continuation = ChatViews.Next(chat)?.Continuation;
        }

        while (continuation is { Length: > 0 })
        {
            ChatResponse response = await innertube
                .GetReplayAsync(page.Settings, continuation, offset, cancellationToken)
                .ConfigureAwait(false);
            chat = response.ContinuationContents?.LiveChatContinuation;
            foreach (ReplayChatItem item in EntriesOf(chat, from))
            {
                yield return item;
            }

            // The place in the video follows every entry, those that carry nothing to report included.
            TimeSpan last = LastOffset(chat);
            offset = last > offset ? last : offset;
            string? next = ChatViews.Next(chat)?.Continuation;
            continuation = next == continuation ? null : next;
        }
    }

    private static TimeSpan LastOffset(ChatContinuation? chat) =>
        TimeSpan.FromMilliseconds(
            ActionsOf(chat).Select(static entry => entry.VideoOffsetTimeMsec).DefaultIfEmpty().Max()
        );

    private static IEnumerable<ReplayItemAction> ActionsOf(ChatContinuation? chat)
    {
        foreach (JsonElement raw in chat?.Actions ?? [])
        {
            if (raw.Deserialize(WireJson.Default.ChatAction)?.ReplayChatItemAction is { } entry)
            {
                yield return entry;
            }
        }
    }

    private IEnumerable<ReplayChatItem> EntriesOf(ChatContinuation? chat, TimeSpan from)
    {
        foreach (ReplayItemAction entry in ActionsOf(chat))
        {
            var offset = TimeSpan.FromMilliseconds(entry.VideoOffsetTimeMsec);
            foreach (JsonElement raw in offset < from ? [] : entry.Actions ?? [])
            {
                if (raw.Deserialize(WireJson.Default.ChatAction) is not { } action)
                {
                    continue;
                }

                ChatItem? item = ChatItemReader.Read(action, time.GetUtcNow());
                GiftItem? gift = GiftReader.Read(action.AddChatItemAction?.Item);
                if (item is not null || gift is not null)
                {
                    yield return new ReplayChatItem
                    {
                        VideoOffset = offset,
                        ChatItem = item,
                        Gift = gift,
                    };
                }
            }
        }
    }
}
