namespace YTLiveChat.Wire;

/// <summary>The data in a watch page.</summary>
internal sealed record WatchPageData
{
    public NavigationEndpoint? CurrentVideoEndpoint { get; init; }

    public WatchPageContents? Contents { get; init; }
}
