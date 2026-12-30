using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using YTLiveChat.DependencyInjection;
using YTLiveChat.Events;
using YTLiveChat.Tools.Commands;
using static YTLiveChat.Tools.Checks.CheckFailedException;

namespace YTLiveChat.Tools.Checks;

/// <summary>Checks how chats are found, read and ended.</summary>
[SuppressMessage("Usage", "MA0076", Justification = "The program runs with the invariant culture.")]
internal sealed class ChatChecks(Channels channels)
{
    private static readonly LiveChatSource _endless = LiveChatSource.FromVideoId(Samples.Endless);

    public IEnumerable<Check> All =>
        [
            new("Chat by video", token => ReadAsync(_endless, token)),
            new("Chat by handle", token => ReadAsync(LiveChannel, token)),
            new("Busiest chat", BusiestAsync),
            new("Top chat and all messages", ViewsAsync),
            new("Waiting room", WaitingRoomAsync),
            new("Channel that is offline", OfflineAsync),
            new("Channel with its stream ignored", IgnoredAsync),
            new("Stream for members", ForMembersAsync),
            new("Stream that is over", token =>
                FailsAsync(Samples.Past, LiveChatFailure.StreamEnded, token)
            ),
            new("Uploaded video", token =>
                FailsAsync(Samples.Upload, LiveChatFailure.NoStream, token)
            ),
            new("Missing video", token =>
                FailsAsync(Samples.Missing, LiveChatFailure.VideoUnavailable, token)
            ),
            new("Missing channel", MissingChannelAsync),
            new("Failed requests", RecoveryAsync),
            new("Chat opened again after five failures", ReopenAsync),
            new("Start, start again, stop", RestartAsync),
            new("Sequences", SequencesAsync),
            new("Raw action log", RawLogAsync),
            new("Dependency injection", DependencyInjectionAsync),
        ];

    private LiveChatSource LiveChannel =>
        channels.One(static s => s.Stream.Status == StreamStatus.Live).Channel;

    private static Task<string> MissingChannelAsync(CancellationToken cancellationToken) =>
        FailsAsync(
            LiveChatSource.FromHandle("this-channel-does-not-exist-4711"),
            LiveChatFailure.ChannelNotFound,
            cancellationToken
        );

    private static async Task<string> RawLogAsync(CancellationToken cancellationToken)
    {
        string folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        string path = Path.Combine(folder, "actions.jsonl");
        ChatWatch watch = await ChatWatch
            .RunAsync(
                _endless,
                TimeSpan.FromSeconds(10),
                cancellationToken,
                new YTLiveChatOptions { RawActionLogPath = path }
            )
            .ConfigureAwait(false);
        int lines = (
            await File.ReadAllLinesAsync(path, cancellationToken).ConfigureAwait(false)
        ).Length;
        Directory.Delete(folder, recursive: true);
        int raised = watch.All<RawActionReceivedEventArgs>().Count();
        Expect(lines == raised && lines > 0, $"{lines} lines for {raised} actions");
        return $"{lines} lines";
    }

    private static async Task<string> RecoveryAsync(CancellationToken cancellationToken)
    {
        using FailingHandler failing = new(failFrom: 3, failTo: 5);
        using HttpClient http = new(failing);
        ChatWatch watch = await ChatWatch
            .RunAsync(
                _endless,
                TimeSpan.FromSeconds(60),
                cancellationToken,
                until: static args => args is ChatRecoveredEventArgs,
                http: http
            )
            .ConfigureAwait(false);
        int errors = watch.All<ErrorOccurredEventArgs>().Count();
        Expect(errors == 3, $"{errors} errors");
        Expect(watch.All<ChatRecoveredEventArgs>().Any(), "it did not recover");
        return $"{errors} errors, then recovered";
    }

    private static async Task<string> SequencesAsync(CancellationToken cancellationToken)
    {
        await using YTLiveChatClient client = new();
        int items = 0;
        await foreach (
            ChatItem _ in client
                .StreamChatItemsAsync(_endless, cancellationToken)
                .ConfigureAwait(false)
        )
        {
            if (++items == 5)
            {
                break;
            }
        }

        int actions = 0;
        await foreach (
            RawActionReceivedEventArgs _ in client
                .StreamRawActionsAsync(_endless, cancellationToken)
                .ConfigureAwait(false)
        )
        {
            if (++actions == 5)
            {
                break;
            }
        }

        return $"{items} items, {actions} raw actions";
    }

    private static async Task<string> FailsAsync(
        LiveChatSource source,
        LiveChatFailure expected,
        CancellationToken cancellationToken
    )
    {
        ChatWatch watch = await ChatWatch
            .RunAsync(source, TimeSpan.FromSeconds(60), cancellationToken)
            .ConfigureAwait(false);
        ChatStoppedEventArgs stopped = watch.All<ChatStoppedEventArgs>().Single();
        return
            stopped is { Reason: ChatStopReason.Failed, Error: LiveChatException error }
            && error.Failure == expected
            ? error.Message
            : throw new CheckFailedException($"{stopped.Reason}: {stopped.Error?.Message}");
    }

    private static async Task<string> ReadAsync(
        LiveChatSource source,
        CancellationToken cancellationToken
    )
    {
        int messages = 0;
        bool metadata = false;
        ChatWatch watch = await ChatWatch
            .RunAsync(source, TimeSpan.FromSeconds(60), cancellationToken, until: args =>
            {
                messages += args is ChatReceivedEventArgs ? 1 : 0;
                metadata |= args is StreamMetadataUpdatedEventArgs;
                return messages > 20 && metadata;
            })
            .ConfigureAwait(false);
        Expect(
            watch.All<InitialPageLoadedEventArgs>().Count() == 1,
            $"the chat did not open; {watch.Errors}"
        );
        Expect(
            watch.All<LivestreamStartedEventArgs>().Count() == 1,
            $"it does not count as live; {watch.Errors}"
        );
        Expect(messages > 0, $"no messages; {watch.Errors}");
        Expect(metadata, $"no metadata; {watch.Errors}");
        Expect(
            watch.All<ChatStoppedEventArgs>().Single().Reason == ChatStopReason.Stopped,
            "it was not stopped"
        );
        ChatItem item = watch.All<ChatReceivedEventArgs>().Last().ChatItem;
        Expect(item.Author is { ChannelId: not "", Name: not "" }, $"{item}");
        return $"{source}: {messages} messages; {watch.Errors}";
    }

    private static async Task<string> DependencyInjectionAsync(CancellationToken cancellationToken)
    {
        ServiceCollection services = new();
        _ = services.AddYTLiveChatClient();
        await using ServiceProvider provider = services.BuildServiceProvider();
        IYTLiveChatClient client = provider.GetRequiredService<IYTLiveChatClient>();
        await foreach (
            ChatItem item in client
                .StreamChatItemsAsync(_endless, cancellationToken)
                .ConfigureAwait(false)
        )
        {
            return $"read \"{item.Message.ToPlainText()}\"";
        }

        throw new CheckFailedException("the chat ended");
    }

    private static Task<string> FailsAsync(
        string video,
        LiveChatFailure expected,
        CancellationToken cancellationToken
    ) => FailsAsync(LiveChatSource.FromVideoId(video), expected, cancellationToken);

    private static async Task<string> ReopenAsync(CancellationToken cancellationToken)
    {
        using FailingHandler failing = new(failFrom: 3, failTo: 8);
        using HttpClient http = new(failing);
        ChatWatch watch = await ChatWatch
            .RunAsync(
                LiveChatSource.FromHandle(Samples.EndlessChannel),
                TimeSpan.FromSeconds(120),
                cancellationToken,
                new YTLiveChatOptions { FollowChannel = true },
                static args => args is ChatRecoveredEventArgs,
                http
            )
            .ConfigureAwait(false);
        string[] ids = watch.MessageIds;
        Expect(watch.All<ChatRecoveredEventArgs>().Any(), $"it did not recover; {watch.Errors}");
        string started = string.Join(
            ", ",
            watch.All<LivestreamStartedEventArgs>().Select(static e => e.VideoId)
        );
        Expect(
            watch.All<LivestreamStartedEventArgs>().Count() == 1,
            $"it should have started once: {started}; {watch.Errors}"
        );
        Expect(!watch.All<LivestreamEndedEventArgs>().Any(), "the stream ended");
        Expect(ids.Distinct(StringComparer.Ordinal).Count() == ids.Length, "messages came twice");
        return $"{watch.All<ErrorOccurredEventArgs>().Count()} errors, {ids.Length} messages, none twice";
    }

    private static async Task<string> RestartAsync(CancellationToken cancellationToken)
    {
        await using YTLiveChatClient client = new();
        List<string> log = [];
        TaskCompletionSource second = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource first = new(TaskCreationOptions.RunContinuationsAsynchronously);
        client.InitialPageLoaded += (_, e) =>
        {
            log.Add(e.VideoId);
            _ = (e.VideoId == Samples.OtherEndless ? second : first).TrySetResult();
        };
        client.ChatStopped += (_, e) => log.Add(e.Reason.ToString());
        client.Start(_endless);
        await first.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
        client.Start(LiveChatSource.FromVideoId(Samples.OtherEndless));
        await second.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
        await client.StopAsync().ConfigureAwait(false);
        string seen = string.Join(", ", log);
        Expect(seen == $"{Samples.Endless}, Stopped, {Samples.OtherEndless}, Stopped", seen);
        return seen;
    }

    private async Task<string> BusiestAsync(CancellationToken cancellationToken)
    {
        ChannelStream busiest = channels.One(static s => s.Stream.Status == StreamStatus.Live);
        List<double> delays = [];
        DateTimeOffset start = TimeProvider.System.GetUtcNow();
        ChatWatch watch = await ChatWatch
            .RunAsync(
                LiveChatSource.FromVideoId(busiest.Stream.VideoId),
                TimeSpan.FromSeconds(60),
                cancellationToken,
                until: args =>
                {
                    // The first answer brings older messages.
                    if (
                        args is ChatReceivedEventArgs { ChatItem: { IsTicker: false } item }
                        && item.Timestamp > start
                    )
                    {
                        delays.Add((TimeProvider.System.GetUtcNow() - item.Timestamp).TotalSeconds);
                    }

                    return false;
                }
            )
            .ConfigureAwait(false);
        string[] ids = watch.MessageIds;
        Expect(delays.Count > 0, $"no new messages; {watch.Errors}");
        Expect(ids.Distinct(StringComparer.Ordinal).Count() == ids.Length, "messages came twice");
        delays.Sort();
        return $"{busiest.Stream.VideoId}, {Samples.Show(busiest.Stream.ViewerCount)} viewers: {delays.Count} new "
            + $"messages in a minute, half within {delays[delays.Count / 2]:F1} s, 19 of 20 within "
            + $"{delays[delays.Count * 19 / 20]:F1} s; {watch.Errors}";
    }

    private async Task<string> ViewsAsync(CancellationToken cancellationToken)
    {
        var source = LiveChatSource.FromVideoId(
            channels.One(static s => s.Stream.Status == StreamStatus.Live).Stream.VideoId
        );
        ChatWatch[] watches = await Task.WhenAll(
                Enum.GetValues<ChatView>()
                    .Select(view =>
                        ChatWatch.RunAsync(
                            source,
                            TimeSpan.FromSeconds(45),
                            cancellationToken,
                            new YTLiveChatOptions { ChatView = view }
                        )
                    )
            )
            .ConfigureAwait(false);
        var ids = Enum.GetValues<ChatView>()
            .Zip(watches, static (view, watch) => (view, watch.MessageIds))
            .ToDictionary();
        string[] all = ids[ChatView.AllMessages];
        string[] top = ids[ChatView.TopChat];
        Expect(all.Length > 0 && top.Length > 0, $"{all.Length} and {top.Length} messages");
        return $"{all.Length} of all, {top.Length} of the top chat, {top.Except(all, StringComparer.Ordinal).Count()} only there";
    }

    private async Task<string> WaitingRoomAsync(CancellationToken cancellationToken)
    {
        DateTimeOffset later = TimeProvider.System.GetUtcNow().AddMinutes(20);
        ChannelStream waiting = channels.One(s => s.Stream.ScheduledAt > later);
        ChatWatch watch = await ChatWatch
            .RunAsync(
                LiveChatSource.FromVideoId(waiting.Stream.VideoId),
                TimeSpan.FromSeconds(40),
                cancellationToken
            )
            .ConfigureAwait(false);
        Expect(
            watch.All<InitialPageLoadedEventArgs>().Any(),
            $"the chat did not open; {watch.Errors}"
        );
        Expect(!watch.All<LivestreamStartedEventArgs>().Any(), "it counts as live");
        return $"{waiting.Stream.VideoId}: {watch.MessageIds.Length} messages; {watch.Errors}";
    }

    private async Task<string> OfflineAsync(CancellationToken cancellationToken)
    {
        HashSet<LiveChatSource> live = [.. channels.Live.Select(static s => s.Channel)];
        LiveChatSource offline = channels.One(s => !live.Contains(s.Channel)).Channel;
        ChatWatch watch = await ChatWatch
            .RunAsync(
                offline,
                TimeSpan.FromSeconds(40),
                cancellationToken,
                new YTLiveChatOptions { FollowChannel = true, OnlyBroadcastingStreams = true }
            )
            .ConfigureAwait(false);
        Expect(
            watch.All<WaitingForLivestreamEventArgs>().Count() == 1,
            $"it does not wait; {watch.Errors}"
        );
        Expect(!watch.All<InitialPageLoadedEventArgs>().Any(), "it found a stream");
        return $"{offline} waits; {watch.Errors}";
    }

    private async Task<string> IgnoredAsync(CancellationToken cancellationToken)
    {
        // A channel with one live stream.
        ChannelStream only = channels
            .Live.GroupBy(static s => s.Channel)
            .First(static g => g.Count() == 1)
            .Single();
        ChatWatch watch = await ChatWatch
            .RunAsync(
                only.Channel,
                TimeSpan.FromSeconds(25),
                cancellationToken,
                new YTLiveChatOptions
                {
                    FollowChannel = true,
                    OnlyBroadcastingStreams = true,
                    IgnoredVideoIds = [only.Stream.VideoId],
                }
            )
            .ConfigureAwait(false);
        Expect(!watch.All<InitialPageLoadedEventArgs>().Any(), "it was read");
        Expect(
            watch.All<WaitingForLivestreamEventArgs>().Any(),
            $"it does not wait; {watch.Errors}"
        );
        return $"{only.Stream.VideoId} of {only.Channel} is passed over; {watch.Errors}";
    }

    private async Task<string> ForMembersAsync(CancellationToken cancellationToken)
    {
        string seen = string.Empty;
        foreach (
            ChannelStream candidate in channels
                .Streams.Where(static s =>
                    s.Stream is { Status: StreamStatus.Past, ViewCount: null }
                )
                .Take(8)
        )
        {
            ChatWatch watch = await ChatWatch
                .RunAsync(
                    LiveChatSource.FromVideoId(candidate.Stream.VideoId),
                    TimeSpan.FromSeconds(30),
                    cancellationToken
                )
                .ConfigureAwait(false);
            LiveChatFailure? failure = (
                watch.All<ChatStoppedEventArgs>().Single().Error as LiveChatException
            )?.Failure;
            if (failure == LiveChatFailure.MembersOnly)
            {
                return $"{candidate.Stream.VideoId}: {failure}";
            }

            seen += $" {candidate.Stream.VideoId}: {failure}";
        }

        throw new CheckFailedException($"none found:{seen}");
    }
}
