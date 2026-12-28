namespace YTLiveChat.Wire;

internal sealed record WatchResult
{
    public PrimaryInfoRenderer? VideoPrimaryInfoRenderer { get; init; }

    public SecondaryInfoRenderer? VideoSecondaryInfoRenderer { get; init; }
}
