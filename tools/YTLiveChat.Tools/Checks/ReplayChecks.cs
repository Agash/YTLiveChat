using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using static YTLiveChat.Tools.Checks.CheckFailedException;

namespace YTLiveChat.Tools.Checks;

/// <summary>Checks the chats of streams that are over.</summary>
[SuppressMessage("Usage", "MA0076", Justification = "The program runs with the invariant culture.")]
internal sealed class ReplayChecks(YTLiveChatClient client)
{
    private const int Entries = 1000;

    public IEnumerable<Check> All =>
        [
            new("Replay from the start", token => ReadAsync(TimeSpan.Zero, token)),
            new("Replay from its middle", token => ReadAsync(TimeSpan.FromHours(2), token)),
            new("Replay to its end", ToTheEndAsync),
            new("Replay of a live stream", LiveAsync),
        ];

    private static string Describe(List<ReplayChatItem> items, TimeSpan from)
    {
        Expect(items.TrueForAll(i => i.VideoOffset >= from), "entries from before the place");
        string[] ids =
        [
            .. items.Select(static i => $"{i.ChatItem?.Id ?? i.Gift?.Id} {i.ChatItem?.IsTicker}"),
        ];
        int twice = ids.Length - ids.Distinct(StringComparer.Ordinal).Count();
        Expect(twice == 0, $"{twice} entries came twice");
        return $"{items.Count} entries from {items[0].VideoOffset} to {items[^1].VideoOffset}, "
            + $"{items.Count(static i => i.ChatItem?.Superchat is not null)} Super Chats";
    }

    private async Task<string> ReadAsync(TimeSpan from, CancellationToken cancellationToken)
    {
        List<ReplayChatItem> items = [];
        await foreach (ReplayChatItem item in EntriesFrom(from, cancellationToken))
        {
            items.Add(item);
            if (items.Count == Entries)
            {
                break;
            }
        }

        Expect(items.Count == Entries, $"only {items.Count} entries");
        return Describe(items, from);
    }

    private async Task<string> ToTheEndAsync(CancellationToken cancellationToken)
    {
        var from = TimeSpan.FromMinutes(215);
        List<ReplayChatItem> items = [];
        await foreach (ReplayChatItem item in EntriesFrom(from, cancellationToken))
        {
            items.Add(item);
        }

        Expect(items.Count > 0, "no entries");
        return Describe(items, from);
    }

    private async Task<string> LiveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await foreach (
                ReplayChatItem _ in client
                    .StreamChatReplayAsync(Samples.Endless, cancellationToken: cancellationToken)
                    .ConfigureAwait(false)
            )
            {
                break;
            }
        }
        catch (LiveChatException exception) when (exception.Failure == LiveChatFailure.NoReplay)
        {
            return exception.Message;
        }

        throw new CheckFailedException("it was read");
    }

    private ConfiguredCancelableAsyncEnumerable<ReplayChatItem> EntriesFrom(
        TimeSpan from,
        CancellationToken cancellationToken
    ) => client.StreamChatReplayAsync(Samples.Past, from, cancellationToken).ConfigureAwait(false);
}
