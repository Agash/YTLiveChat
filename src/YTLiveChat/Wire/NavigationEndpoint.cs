namespace YTLiveChat.Wire;

internal sealed record NavigationEndpoint
{
    public CommandMetadata? CommandMetadata { get; init; }

    public UrlEndpoint? UrlEndpoint { get; init; }

    public WatchEndpoint? WatchEndpoint { get; init; }

    public BrowseEndpoint? BrowseEndpoint { get; init; }
}
