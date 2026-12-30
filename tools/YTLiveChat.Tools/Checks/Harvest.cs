using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using YTLiveChat.Events;
using YTLiveChat.Tools.Commands;

namespace YTLiveChat.Tools.Checks;

/// <summary>
/// Follows many chats at once and keeps count of every kind of thing they brought, and of what YouTube sent that the
/// library raised nothing for.
/// </summary>
[SuppressMessage("Usage", "MA0076", Justification = "The program runs with the invariant culture.")]
internal sealed class Harvest
{
    private const int SampleLength = 4000;

    // Raise nothing on purpose: the place of a message YouTube still looks at, which a replacement or a deletion
    // follows, and an empty command.
    private static readonly HashSet<string> _silent =
    [
        with(StringComparer.Ordinal),
        "addChatItemAction liveChatPlaceholderItemRenderer",
        "liveChatReportModerationStateCommand",
    ];

    private readonly Lock _gate = new();
    private readonly Dictionary<string, (int Count, string Sample)> _kinds =
    [
        with(StringComparer.Ordinal),
    ];
    private readonly Dictionary<string, (int Count, string Sample)> _unread =
    [
        with(StringComparer.Ordinal),
    ];

    private int _wentLive;

    public int Actions { get; private set; }

    public int WentLive => _wentLive;

    /// <summary>Reads the busiest live chats, and the rooms of streams that start in the meantime.</summary>
    public async Task ReadLiveAsync(
        Channels channels,
        TimeSpan time,
        int most,
        CancellationToken cancellationToken
    )
    {
        DateTimeOffset now = TimeProvider.System.GetUtcNow();
        ChannelStream[] starting =
        [
            .. channels.Streams.Where(s =>
                s.Stream.ScheduledAt > now.AddMinutes(-5) && s.Stream.ScheduledAt < now + time
            ),
        ];
        HashSet<string> rooms =
        [
            with(StringComparer.Ordinal),
            .. starting.Select(static s => s.Stream.VideoId),
        ];
        await Task.WhenAll(
                channels
                    .Live.Take(most)
                    .Concat(starting)
                    .Select(async stream =>
                    {
                        string video = stream.Stream.VideoId;
                        await using YTLiveChatClient client = new(
                            logger: new WarningLogger(warning => AddUnread("log", warning))
                        );
                        TaskCompletionSource stopped = new(
                            TaskCreationOptions.RunContinuationsAsynchronously
                        );
                        bool wasRaised = false;
                        ClientEvents.Subscribe(client, args =>
                        {
                            Add(args, video);
                            switch (args)
                            {
                                case RawActionReceivedEventArgs raw:
                                    Add(raw, wasRaised || raw.ParsedChatItem is not null, video);
                                    wasRaised = false;
                                    break;
                                case ChatStoppedEventArgs:
                                    _ = stopped.TrySetResult();
                                    break;
                                case LivestreamStartedEventArgs when rooms.Contains(video):
                                    _ = Interlocked.Increment(ref _wentLive);
                                    break;
                                // These come from requests of their own and belong to no action.
                                case EntityMutationReceivedEventArgs
                                or StreamMetadataUpdatedEventArgs:
                                case CreatorGoalReceivedEventArgs or ReactionsReceivedEventArgs:
                                case ReplyCountReceivedEventArgs or LivestreamStartedEventArgs:
                                case InitialPageLoadedEventArgs
                                or ErrorOccurredEventArgs
                                or ChatRecoveredEventArgs:
                                    break;
                                default:
                                    wasRaised = true;
                                    break;
                            }
                        });
                        client.Start(LiveChatSource.FromVideoId(video));
                        _ = await Task.WhenAny(
                                stopped.Task,
                                Task.Delay(time, TimeProvider.System, cancellationToken)
                            )
                            .ConfigureAwait(false);
                    })
            )
            .ConfigureAwait(false);
    }

    /// <summary>Reads the start of replays, whose paid entries make up for what the live chats did not have.</summary>
    public async Task ReadReplaysAsync(
        YTLiveChatClient client,
        IEnumerable<string> videos,
        int entries,
        CancellationToken cancellationToken
    ) =>
        await Parallel
            .ForEachAsync(videos, cancellationToken, async (video, token) =>
            {
                int left = entries;
                try
                {
                    await foreach (
                        ReplayChatItem item in client
                            .StreamChatReplayAsync(video, cancellationToken: token)
                            .ConfigureAwait(false)
                    )
                    {
                        if (item.Gift is { } gift)
                        {
                            Add(new GiftReceivedEventArgs { Gift = gift }, video);
                        }

                        if (item.ChatItem is { } message)
                        {
                            Add(new ChatReceivedEventArgs { ChatItem = message }, video);
                        }

                        if (--left == 0)
                        {
                            break;
                        }
                    }
                }
                catch (Exception exception)
                    when (exception is LiveChatException or HttpRequestException)
                {
                    Console.WriteLine($"\nReplay of {video}: {exception.Message}");
                }
            })
            .ConfigureAwait(false);

    /// <summary>Prints what came and what did not.</summary>
    /// <returns>How many kinds of things were not understood.</returns>
    public int Print()
    {
        Console.WriteLine("\n| Kind | Seen | For example in |\n|---|---|---|");
        foreach ((string name, _) in EventKinds.All)
        {
            Console.WriteLine(
                _kinds.TryGetValue(name, out (int Count, string Sample) seen)
                    ? $"| {name} | {seen.Count:N0} | {seen.Sample} |"
                    : $"| {name} | not seen | |"
            );
        }

        Console.WriteLine("\n| Not understood | Seen | For example |\n|---|---|---|");
        int unknown = 0;
        foreach ((string name, _) in EventKinds.Unknown)
        {
            if (_kinds.TryGetValue(name, out (int Count, string Sample) seen))
            {
                unknown++;
                Console.WriteLine($"| {name} | {seen.Count:N0} | {seen.Sample} |");
            }
        }

        foreach (
            (string name, (int count, string sample)) in _unread.OrderByDescending(static u =>
                u.Value.Count
            )
        )
        {
            Console.WriteLine(
                $"| {name} raises nothing | {count:N0} | `{sample.Replace("|", "\\|", StringComparison.Ordinal)}` |"
            );
        }

        return unknown + _unread.Count;
    }

    // The action, and for one that adds an entry its kind.
    private static string NameOf(JsonElement action)
    {
        string name = NameIn(action);
        return
            action.TryGetProperty(name, out JsonElement body)
            && body.ValueKind == JsonValueKind.Object
            && body.TryGetProperty("item", out JsonElement item)
            ? $"{name} {NameIn(item)}"
            : name;
    }

    private static string NameIn(JsonElement element) =>
        element
            .EnumerateObject()
            .Select(static p => p.Name)
            .FirstOrDefault(static n => n != "clickTrackingParams")
        ?? "nothing";

    private void Add(EventArgs args, string video)
    {
        lock (_gate)
        {
            foreach ((string name, _) in EventKinds.All.Where(kind => kind.Matches(args)))
            {
                _kinds[name] = (_kinds.GetValueOrDefault(name).Count + 1, video);
            }

            foreach ((string name, _) in EventKinds.Unknown.Where(kind => kind.Matches(args)))
            {
                _kinds[name] = (_kinds.GetValueOrDefault(name).Count + 1, $"{video} `{args}`");
            }
        }
    }

    private void Add(RawActionReceivedEventArgs raw, bool wasRaised, string video)
    {
        lock (_gate)
        {
            Actions++;
            if (wasRaised)
            {
                return;
            }
        }

        string name = NameOf(raw.RawAction);
        if (!_silent.Contains(name))
        {
            AddUnread(name, $"{video} {raw.RawAction.GetRawText()}");
        }
    }

    private void AddUnread(string name, string sample)
    {
        lock (_gate)
        {
            _unread[name] = (
                _unread.GetValueOrDefault(name).Count + 1,
                (sample.Length > SampleLength ? sample[..SampleLength] : sample).ReplaceLineEndings(
                    " "
                )
            );
        }
    }
}
