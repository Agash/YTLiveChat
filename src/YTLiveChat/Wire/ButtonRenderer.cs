namespace YTLiveChat.Wire;

internal sealed record ButtonRenderer
{
    public NavigationEndpoint? NavigationEndpoint { get; init; }

    public NavigationEndpoint? Command { get; init; }
}
