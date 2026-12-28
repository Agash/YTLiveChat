namespace YTLiveChat.Tests.TestData;

/// <summary>Records every event of a client and waits for the ones a test is about.</summary>
internal sealed class EventRecorder
{
    private readonly List<EventArgs> _events = [];
    private readonly List<(
        Func<EventArgs, bool> Matches,
        TaskCompletionSource<EventArgs> Found
    )> _waiting = [];

    public EventRecorder(IYTLiveChatClient client)
    {
        client.InitialPageLoaded += Add;
        client.ChatStopped += Add;
        client.ErrorOccurred += Add;
        client.ChatRecovered += Add;
        client.LivestreamStarted += Add;
        client.LivestreamEnded += Add;
        client.LivestreamInaccessible += Add;
        client.WaitingForLivestream += Add;
        client.ChatReceived += Add;
        client.GiftReceived += Add;
        client.GiftComboUpdated += Add;
        client.PollUpdated += Add;
        client.PollClosed += Add;
        client.RawActionReceived += Add;
        client.CreatorGoalReceived += Add;
        client.EntityMutationReceived += Add;
    }

    /// <summary>The events of a kind so far.</summary>
    public IReadOnlyList<T> All<T>()
        where T : EventArgs
    {
        lock (_events)
        {
            return [.. _events.OfType<T>()];
        }
    }

    /// <summary>Waits for an event, which may have been raised already.</summary>
    public async Task<T> WaitForAsync<T>(
        CancellationToken cancellationToken,
        Func<T, bool>? matches = null
    )
        where T : EventArgs
    {
        bool Matches(EventArgs args) => args is T typed && (matches is null || matches(typed));
        TaskCompletionSource<EventArgs> found = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        lock (_events)
        {
            if (_events.Find(Matches) is { } known)
            {
                return (T)known;
            }

            _waiting.Add((Matches, found));
        }

        return (T)await found.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    private void Add(object? sender, EventArgs args)
    {
        lock (_events)
        {
            _events.Add(args);
            foreach (
                (Func<EventArgs, bool> matches, TaskCompletionSource<EventArgs> found) in _waiting
            )
            {
                if (matches(args))
                {
                    _ = found.TrySetResult(args);
                }
            }
        }
    }
}
