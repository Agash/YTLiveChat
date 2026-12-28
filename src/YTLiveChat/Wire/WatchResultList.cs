namespace YTLiveChat.Wire;

internal sealed record WatchResultList
{
    public IReadOnlyList<WatchResult>? Contents { get; init; }
}
