namespace YTLiveChat.Wire;

internal sealed record OwnerRenderer
{
    public TextNode? Title { get; init; }

    public NavigationEndpoint? NavigationEndpoint { get; init; }
}
