using System.Collections.Concurrent;
using YTLiveChat.Events;

namespace YTLiveChat.Tools.Checks;

/// <summary>Reads a chat for a while and keeps what it raised.</summary>
internal sealed class ChatWatch
{
    private readonly ConcurrentQueue<EventArgs> _events = new();

    public string[] MessageIds =>
        [
            .. All<ChatReceivedEventArgs>()
                .Where(static e => !e.ChatItem.IsTicker)
                .Select(static e => e.ChatItem.Id),
        ];

    public string Errors =>
        All<ErrorOccurredEventArgs>().Any()
            ? "errors: "
                + string.Join(
                    "; ",
                    All<ErrorOccurredEventArgs>().Select(static e => e.Error.Message)
                )
            : "no errors";

    /// <summary>Reads until an event matches, the chat stops or the time is over.</summary>
    public static async Task<ChatWatch> RunAsync(
        LiveChatSource source,
        TimeSpan time,
        CancellationToken cancellationToken,
        YTLiveChatOptions? options = null,
        Func<EventArgs, bool>? until = null,
        HttpClient? http = null
    )
    {
        ChatWatch watch = new();
        await using YTLiveChatClient client = new(options, http);
        TaskCompletionSource done = new(TaskCreationOptions.RunContinuationsAsynchronously);
        ClientEvents.Subscribe(client, args =>
        {
            watch._events.Enqueue(args);
            if (until?.Invoke(args) == true || args is ChatStoppedEventArgs)
            {
                _ = done.TrySetResult();
            }
        });
        client.Start(source);
        _ = await Task.WhenAny(done.Task, Task.Delay(time, TimeProvider.System, cancellationToken))
            .ConfigureAwait(false);
        await client.StopAsync().ConfigureAwait(false);
        return watch;
    }

    public IEnumerable<T> All<T>()
        where T : EventArgs => _events.OfType<T>();
}
