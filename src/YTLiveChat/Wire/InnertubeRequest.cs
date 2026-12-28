namespace YTLiveChat.Wire;

/// <summary>The body of every InnerTube request; what a request does not need stays out.</summary>
internal sealed record InnertubeRequest
{
    public required RequestContext Context { get; init; }

    public string? VideoId { get; init; }

    public string? Continuation { get; init; }

    public PlayerState? CurrentPlayerState { get; init; }
}
